from __future__ import annotations

import argparse
import json
from dataclasses import dataclass
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

import numpy as np
import pandas as pd


DEFAULT_TICKERS = ["AAPL", "NVDA", "SPY"]


@dataclass(frozen=True)
class PriceResult:
    prices: pd.DataFrame
    source: str
    warning: str | None = None


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Run the Stock Research Lab smoke demo.")
    parser.add_argument("--tickers", nargs="+", default=DEFAULT_TICKERS)
    parser.add_argument("--period", default="6mo")
    parser.add_argument("--out", default="artifacts/stock_lab")
    return parser.parse_args()


def load_prices(tickers: list[str], period: str) -> PriceResult:
    try:
        import yfinance as yf

        data = yf.download(
            tickers,
            period=period,
            auto_adjust=True,
            progress=False,
            threads=False,
        )
        prices = _extract_close(data, tickers)
        if prices.empty:
            raise RuntimeError("yfinance returned no close prices")
        return PriceResult(prices=prices, source="yfinance")
    except Exception as exc:  # External market data can be flaky in CI.
        return PriceResult(
            prices=sample_prices(tickers),
            source="sample",
            warning=f"yfinance unavailable, used deterministic sample data: {exc}",
        )


def _extract_close(data: pd.DataFrame, tickers: list[str]) -> pd.DataFrame:
    if isinstance(data.columns, pd.MultiIndex):
        if "Close" in data.columns.get_level_values(0):
            close = data["Close"]
        elif "Close" in data.columns.get_level_values(-1):
            close = data.xs("Close", axis=1, level=-1)
        else:
            close = pd.DataFrame()
    else:
        close = data[["Close"]] if "Close" in data else pd.DataFrame()
        if len(tickers) == 1 and not close.empty:
            close.columns = [tickers[0]]

    close = close.dropna(how="all")
    if isinstance(close, pd.Series):
        close = close.to_frame(name=tickers[0])
    return close.loc[:, [col for col in close.columns if str(col) in tickers]]


def sample_prices(tickers: list[str], rows: int = 126) -> pd.DataFrame:
    index = pd.bdate_range(end=pd.Timestamp.today().normalize(), periods=rows)
    values: dict[str, np.ndarray] = {}
    for offset, ticker in enumerate(tickers):
        base = 100 + offset * 35
        drift = np.linspace(0, 18 + offset * 4, rows)
        cycle = np.sin(np.linspace(0, 7, rows) + offset) * (2 + offset)
        values[ticker] = base + drift + cycle
    return pd.DataFrame(values, index=index)


def fetch_yfinance_profiles(tickers: list[str]) -> dict[str, dict[str, Any]]:
    profiles: dict[str, dict[str, Any]] = {}
    try:
        import yfinance as yf
    except Exception as exc:
        return {ticker: {"status": "unavailable", "reason": str(exc)} for ticker in tickers}

    for ticker in tickers:
        try:
            info = yf.Ticker(ticker).fast_info
            profiles[ticker] = {
                "status": "ok",
                "last_price": _json_safe(getattr(info, "last_price", None)),
                "market_cap": _json_safe(getattr(info, "market_cap", None)),
                "currency": _json_safe(getattr(info, "currency", None)),
            }
        except Exception as exc:
            profiles[ticker] = {"status": "degraded", "reason": str(exc)}
    return profiles


def run_finance_toolkit_probe(tickers: list[str]) -> dict[str, Any]:
    try:
        from financetoolkit import Toolkit

        toolkit = Toolkit(tickers, start_date="2023-01-01")
        ratios = toolkit.ratios.collect_profitability_ratios()
        return {
            "status": "ok",
            "rows": int(getattr(ratios, "shape", [0])[0]),
            "columns": int(getattr(ratios, "shape", [0, 0])[1]),
        }
    except Exception as exc:
        return {
            "status": "degraded",
            "reason": f"FinanceToolkit probe skipped or failed: {exc}",
        }


def run_vectorbt_backtest(prices: pd.DataFrame) -> dict[str, Any]:
    try:
        import vectorbt as vbt

        close = prices.dropna(how="all").ffill()
        fast = vbt.MA.run(close, window=10)
        slow = vbt.MA.run(close, window=30)
        entries = fast.ma_crossed_above(slow)
        exits = fast.ma_crossed_below(slow)
        portfolio = vbt.Portfolio.from_signals(close, entries, exits, init_cash=10_000, freq="1D")
        total_return = portfolio.total_return()
        max_drawdown = portfolio.max_drawdown()
        trades = portfolio.trades.count()
        return {
            "status": "ok",
            "engine": "vectorbt",
            "total_return": _series_to_dict(total_return),
            "max_drawdown": _series_to_dict(max_drawdown),
            "trades": _series_to_dict(trades),
        }
    except Exception as exc:
        return {
            "status": "degraded",
            "engine": "pandas-fallback",
            "reason": str(exc),
            "total_return": _series_to_dict(prices.iloc[-1] / prices.iloc[0] - 1),
            "max_drawdown": _series_to_dict((prices / prices.cummax() - 1).min()),
            "trades": {str(col): 0 for col in prices.columns},
        }


def check_openbb() -> dict[str, str]:
    try:
        from openbb import obb  # noqa: F401

        return {"status": "ok", "detail": "OpenBB import succeeded."}
    except Exception as exc:
        return {"status": "optional_missing", "detail": str(exc)}


def load_awesome_quant_links() -> list[dict[str, Any]]:
    path = Path(__file__).parent / "resources" / "awesome_quant_links.json"
    return json.loads(path.read_text(encoding="utf-8"))


def build_summary(tickers: list[str], period: str, price_result: PriceResult) -> dict[str, Any]:
    return {
        "generated_at": datetime.now(timezone.utc).isoformat(),
        "tickers": tickers,
        "period": period,
        "price_source": price_result.source,
        "price_warning": price_result.warning,
        "yfinance_profiles": fetch_yfinance_profiles(tickers),
        "finance_toolkit": run_finance_toolkit_probe(tickers),
        "vectorbt_backtest": run_vectorbt_backtest(price_result.prices),
        "openbb": check_openbb(),
        "awesome_quant": load_awesome_quant_links(),
    }


def write_report(out_dir: Path, summary: dict[str, Any], prices: pd.DataFrame) -> None:
    out_dir.mkdir(parents=True, exist_ok=True)
    prices.to_csv(out_dir / "prices.csv", index_label="date")
    (out_dir / "summary.json").write_text(
        json.dumps(summary, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    lines = [
        "# Stock Research Lab Smoke Report",
        "",
        f"- Generated: {summary['generated_at']}",
        f"- Tickers: {', '.join(summary['tickers'])}",
        f"- Price source: {summary['price_source']}",
        f"- FinanceToolkit: {summary['finance_toolkit']['status']}",
        f"- vectorbt: {summary['vectorbt_backtest']['status']} ({summary['vectorbt_backtest']['engine']})",
        f"- OpenBB: {summary['openbb']['status']}",
        "",
        "## vectorbt total return",
        "",
    ]
    for ticker, value in summary["vectorbt_backtest"]["total_return"].items():
        lines.append(f"- {ticker}: {value:.2%}")
    lines.extend(
        [
            "",
            "## awesome-quant navigation",
            "",
            *[f"- [{item['name']}]({item['url']}): {item['role']}" for item in summary["awesome_quant"]],
            "",
            "Research output only. This is not investment advice.",
        ]
    )
    (out_dir / "report.md").write_text("\n".join(lines), encoding="utf-8")


def _series_to_dict(value: Any) -> dict[str, float | int]:
    if isinstance(value, pd.Series):
        return {_label_for_key(k): _json_safe(v) for k, v in value.items()}
    if isinstance(value, pd.DataFrame):
        flattened = value.iloc[0] if len(value.index) else pd.Series(dtype=float)
        return {_label_for_key(k): _json_safe(v) for k, v in flattened.items()}
    return {"portfolio": _json_safe(value)}


def _label_for_key(key: Any) -> str:
    if isinstance(key, tuple) and key:
        return str(key[-1])
    return str(key)


def _json_safe(value: Any) -> Any:
    if value is None:
        return None
    if isinstance(value, (np.integer,)):
        return int(value)
    if isinstance(value, (np.floating, float)):
        if np.isnan(value) or np.isinf(value):
            return None
        return float(value)
    return value


def main() -> int:
    args = parse_args()
    tickers = [ticker.upper() for ticker in args.tickers]
    price_result = load_prices(tickers, args.period)
    summary = build_summary(tickers, args.period, price_result)
    write_report(Path(args.out), summary, price_result.prices)
    print(json.dumps(summary, ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
