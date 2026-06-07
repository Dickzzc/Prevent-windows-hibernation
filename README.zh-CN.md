# Prevent Windows Hibernation

[English](README.md) | [简体中文](README.zh-CN.md)

Prevent Windows Hibernation 是一个 Windows 托盘小工具，用来在电脑长时间没有键盘和鼠标操作时，自动阻止 Windows 10/11 锁屏、睡眠或休眠。

它适合普通桌面用户使用。程序安装后常驻系统托盘，监测真实的键盘和鼠标空闲时间，并在达到你设置的时间后执行防锁屏动作。

## 功能

- 可设置为开机自启动。
- 安装后在系统托盘长期运行。
- 使用 Windows `GetLastInputInfo` API 检测键盘和鼠标空闲时间。
- 空闲触发时间可自由设置，范围为 1 到 240 分钟。
- 支持两种防锁屏方式：
  - Windows 唤醒 API：使用 `SetThreadExecutionState`，不产生可见输入。
  - 模拟按键：使用 `SendInput` 发送按键。
- 模拟按键默认使用 `F15`，相比 Space 更不容易影响当前正在使用的软件。
- 配置保存到 `%AppData%\PreventWindowsHibernation\settings.json`。

## 安装

从 GitHub Releases 下载 `PreventWindowsHibernationSetup.exe`，双击运行即可安装。

安装过程中可以选择是否开机自启动。安装完成后，程序会自动启动并打开设置窗口。请设置空闲触发时间，勾选启用保护，然后保存。

## 使用

程序启动后会显示在 Windows 右下角通知区域。

托盘菜单包含：

- `Settings...`：打开设置窗口。
- `Pause protection` / `Resume protection`：暂停或恢复防锁屏保护。
- `Run keep-awake now`：立即执行一次防锁屏动作。
- `Start with Windows`：开启或关闭当前用户的开机自启动。
- `Stock Research Lab`：打开本地美股研究报告；如果报告还没生成，则打开 Python sidecar 文档。
- `Exit`：退出程序。

## Stock Research Lab

本仓库新增了 `stock_lab/` Python 3.11 sidecar，用来跑美股研究 smoke test。它集成：

- `yfinance`：拉取 Yahoo Finance 行情和 ticker 元数据。
- `FinanceToolkit`：做基本面分析探针。
- `vectorbt`：跑双均线策略回测 smoke test。
- `OpenBB`：作为可选的重型深度研究层，不默认塞进托盘主进程。
- `awesome-quant`：作为项目内量化资源导航。

本地运行：

```powershell
py -3.11 -m venv .venv-stock-lab
.\.venv-stock-lab\Scripts\python -m pip install -U pip
.\.venv-stock-lab\Scripts\python -m pip install -r stock_lab\requirements.txt
.\.venv-stock-lab\Scripts\python -m stock_lab.demo --tickers AAPL NVDA SPY --period 6mo --out artifacts\stock_lab
.\.venv-stock-lab\Scripts\python -m pytest stock_lab\tests
```

GitHub Actions 中的 `Stock Research Lab` workflow 会跑同一条 smoke path，并上传 `artifacts\stock_lab`。该模块只输出研究结果，不会下单，也不构成投资建议。

## 本地构建

需要：

- Windows 10 或 Windows 11
- .NET 8 SDK
- Inno Setup 6

编译程序：

```powershell
dotnet build .\PreventWindowsHibernation.sln -c Release
```

发布自包含 Windows 程序：

```powershell
dotnet publish .\src\PreventWindowsHibernation\PreventWindowsHibernation.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o .\artifacts\publish
```

生成安装包。Inno Setup 通常安装在 `C:\Program Files (x86)\Inno Setup 6`，如果是当前用户安装，也可能在 `%LOCALAPPDATA%\Programs\Inno Setup 6`：

```powershell
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" .\installer\PreventWindowsHibernation.iss
```

安装包会生成到 `artifacts\installer\PreventWindowsHibernationSetup.exe`。

## 说明

本项目故意使用托盘应用，而不是 Windows 服务。Windows 服务运行在非交互会话中，无法稳定模拟当前用户桌面里的键盘和鼠标输入。

## 许可证

MIT
