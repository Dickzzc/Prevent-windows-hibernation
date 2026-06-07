from __future__ import annotations

import json

from stock_lab import demo


def test_sample_prices_has_requested_tickers() -> None:
    prices = demo.sample_prices(["AAPL", "NVDA"], rows=20)

    assert list(prices.columns) == ["AAPL", "NVDA"]
    assert len(prices) == 20
    assert prices.notna().all().all()


def test_backtest_returns_core_metrics() -> None:
    prices = demo.sample_prices(["AAPL", "SPY"], rows=80)

    result = demo.run_vectorbt_backtest(prices)

    assert result["status"] in {"ok", "degraded"}
    assert "total_return" in result
    assert set(result["total_return"]) == {"AAPL", "SPY"}


def test_awesome_quant_links_are_packaged() -> None:
    links = demo.load_awesome_quant_links()

    names = {item["name"] for item in links}
    assert {"awesome-quant", "yfinance", "OpenBB", "FinanceToolkit", "vectorbt"} <= names


def test_write_report_outputs_expected_files(tmp_path) -> None:
    prices = demo.sample_prices(["NVDA"], rows=50)
    summary = {
        "generated_at": "2026-01-01T00:00:00+00:00",
        "tickers": ["NVDA"],
        "price_source": "sample",
        "finance_toolkit": {"status": "degraded"},
        "vectorbt_backtest": {
            "status": "ok",
            "engine": "vectorbt",
            "total_return": {"NVDA": 0.12},
        },
        "openbb": {"status": "optional_missing"},
        "awesome_quant": demo.load_awesome_quant_links(),
    }

    demo.write_report(tmp_path, summary, prices)

    assert (tmp_path / "prices.csv").exists()
    assert (tmp_path / "report.md").read_text(encoding="utf-8").startswith("# Stock Research Lab")
    parsed = json.loads((tmp_path / "summary.json").read_text(encoding="utf-8"))
    assert parsed["tickers"] == ["NVDA"]
