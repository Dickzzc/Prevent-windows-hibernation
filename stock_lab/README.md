# Stock Research Lab

Stock Research Lab is a lightweight Python sidecar for the Windows tray app. It keeps market-research dependencies out of the tray process while making the project useful for US stock data checks, fundamentals exploration, and strategy smoke tests.

## Run Locally

Use Python 3.11.

```powershell
py -3.11 -m venv .venv-stock-lab
.\.venv-stock-lab\Scripts\python -m pip install -U pip
.\.venv-stock-lab\Scripts\python -m pip install -r stock_lab\requirements.txt
.\.venv-stock-lab\Scripts\python -m stock_lab.demo --tickers AAPL NVDA SPY --period 6mo --out artifacts\stock_lab
.\.venv-stock-lab\Scripts\python -m pytest stock_lab\tests
```

OpenBB is optional because it is significantly heavier:

```powershell
.\.venv-stock-lab\Scripts\python -m pip install -r stock_lab\requirements-openbb.txt
```

## Outputs

The demo writes these files to the output directory:

- `prices.csv`: close prices used by the smoke backtest.
- `summary.json`: integration status, yfinance metadata, fundamental-analysis status, vectorbt results, and OpenBB availability.
- `report.md`: a small human-readable report.

This module is for research and education only. It does not place trades and is not investment advice.
