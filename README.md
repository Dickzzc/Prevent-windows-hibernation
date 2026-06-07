# Prevent Windows Hibernation

[English](README.md) | [简体中文](README.zh-CN.md)

Prevent Windows Hibernation is a small Windows tray app that keeps a Windows 10 or Windows 11 PC from locking, sleeping, or hibernating after a configurable idle period.

It is designed for personal use on a normal desktop session. It runs in the system tray, watches real keyboard and mouse idle time, and triggers a keep-awake action when the configured idle limit is reached.

## Features

- Starts with Windows, if enabled during install or in the settings window.
- Runs continuously from the system tray.
- Detects keyboard and mouse idle time with the Windows `GetLastInputInfo` API.
- Lets you freely set the idle trigger time from 1 to 240 minutes.
- Supports two keep-awake methods:
  - Windows wake API, using `SetThreadExecutionState`.
  - Simulated key press, using `SendInput`.
- Defaults the simulated key to `F15`, which is less likely to affect active apps than Space.
- Saves settings in `%AppData%\PreventWindowsHibernation\settings.json`.

## Install

Download `PreventWindowsHibernationSetup.exe` from GitHub Releases and run it.

During installation, you can choose whether the app should start automatically with Windows. After installation, the app launches and opens the settings window. Choose an idle time, enable protection, then save.

## Use

After the app starts, it appears in the Windows notification area.

Tray menu actions:

- `Settings...`: open the settings window.
- `Pause protection` / `Resume protection`: toggle keep-awake behavior.
- `Run keep-awake now`: trigger one keep-awake action immediately.
- `Start with Windows`: toggle current-user startup.
- `Stock Research Lab`: open the local stock research report if it exists, or the Python sidecar documentation.
- `Exit`: close the app.

## Stock Research Lab

This repository includes a Python 3.11 sidecar under `stock_lab/` for US stock research smoke tests. It integrates:

- `yfinance` for Yahoo Finance price and ticker metadata checks.
- `FinanceToolkit` for fundamental-analysis probes.
- `vectorbt` for a dual-moving-average backtest smoke test.
- `OpenBB` as an optional heavier deep-research layer.
- `awesome-quant` as a curated resource navigation file.

Run it locally:

```powershell
py -3.11 -m venv .venv-stock-lab
.\.venv-stock-lab\Scripts\python -m pip install -U pip
.\.venv-stock-lab\Scripts\python -m pip install -r stock_lab\requirements.txt
.\.venv-stock-lab\Scripts\python -m stock_lab.demo --tickers AAPL NVDA SPY --period 6mo --out artifacts\stock_lab
.\.venv-stock-lab\Scripts\python -m pytest stock_lab\tests
```

The `Stock Research Lab` GitHub Actions workflow runs the same smoke path and uploads `artifacts\stock_lab`. This module is research output only and does not place trades.

## Build Locally

Requirements:

- Windows 10 or Windows 11
- .NET 8 SDK
- Inno Setup 6

Build the app:

```powershell
dotnet build .\PreventWindowsHibernation.sln -c Release
```

Publish a self-contained Windows build:

```powershell
dotnet publish .\src\PreventWindowsHibernation\PreventWindowsHibernation.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o .\artifacts\publish
```

Create the installer. Inno Setup is commonly installed in `C:\Program Files (x86)\Inno Setup 6`, or under `%LOCALAPPDATA%\Programs\Inno Setup 6` for a current-user install:

```powershell
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" .\installer\PreventWindowsHibernation.iss
```

The installer is written to `artifacts\installer\PreventWindowsHibernationSetup.exe`.

## Notes

This project intentionally uses a tray app instead of a Windows service. Windows services run outside the interactive user session, which makes simulated keyboard and mouse input unreliable for this use case.

## License

MIT
