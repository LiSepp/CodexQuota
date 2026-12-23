# CodexQuota（紧凑任务栏分支）

中文 | [English](README.en.md)

原生 Windows 任务栏组件，用于显示你的 Codex 配额：会话与每周剩余百分比、重置倒计时、额度以及可用重置次数，点击磁贴可展开详情面板。

本分支（`compact-taskbar-widget`）基于上游 [JulienMaille/CodexQuota](https://github.com/JulienMaille/CodexQuota) 提交 `3e1822713f2f7d1b4a3124b2f485324c5fcdf070`（上游源自 MIT 协议的 [TaskbarQuota](https://github.com/zioder/TaskbarQuota)），专门面向**任务栏空间有限**的场景优化了任务栏磁贴布局。

## 本分支改动

仅修改任务栏组件（`WidgetSummary.xaml`、`WidgetSummary.xaml.cs`），**详情面板文案、时间格式、额度计算、刷新、颜色与避让定位逻辑保持不变**：

- 恢复进度条的同时收紧宽度：在 144 DPI（150% 缩放）下，物理宽度由约 **504 px** 缩减至约 **351 px**（234 逻辑 px）。
- 去掉「额度」「重置」文字标签，仅保留数值（例如 `1,740.7`、`1 3d1h`）。
- 倒计时改为紧凑无空格格式（例如 `3d19h`、`5h20m`），着色逻辑继续基于原始带空格的 `ResetDescription` 解析。
- 渲染与宽度测量共用同一套紧凑文本，并保留三位数百分比下限避免截断。
- 仅添加宽度 `> 0` 的网格列，避免空列产生多余列间距。
- 收紧 `Root.Padding`（`4,3` → `3,3`）与 `PanelColumnSpacing`（`5` → `4`）。

## 截图

### 紧凑任务栏效果（本分支）

![CodexQuota 紧凑任务栏组件效果](docs/screenshots/compact-taskbar.png)

### 上游原始效果

![CodexQuota 任务栏组件](docs/screenshots/taskbar.png)

![CodexQuota 详情面板](docs/screenshots/flyout.png)

## 原项目功能

- 任务栏磁贴：显示剩余配额进度条与重置倒计时，24 小时内重置可切换为精确本地时间（可开关）。
- 详情面板：显示套餐与邮箱、各项额度进度条（会话、每周、每月、模型、额度）、重置倒计时、余额及最早到期的重置次数。
- 活动热力图：GitHub 风格 22 周每日 Token 热力图（较早日期由本地会话日志补齐）。
- 外观设置（持久化于 `HKCU\Software\CodexQuota`）：图标、进度条、百分比着色（≤50% 橙色，≤20% 红色）。
- 托盘菜单：移动、重置位置、刷新、退出。
- 自动发送：会话重置时自动点击一次 Codex 发送按钮提交当前输入框内容（单次触发后自动取消）。
- 开机自启动。

## 安装

上游正式版可从 [Releases 页面](https://github.com/JulienMaille/CodexQuota/releases) 下载 `CodexQuotaSetup-<version>-x64.exe`（ARM Windows 使用 `-arm64`）。未签名程序可能触发 SmartScreen 提示，选择「更多信息 → 仍要运行」。

使用前需先执行 `codex login`（或在 `%USERPROFILE%\.codex\auth.json` 中配置 `OPENAI_API_KEY`）。

## 构建、测试与发布

需要 Windows 11（或 Windows 10 19041+）及 .NET SDK 9.0.x。

```powershell
dotnet build CodexQuota.slnx -c Release
dotnet test CodexQuota.slnx -c Release
dotnet publish src/CodexQuota.App/CodexQuota.App.csproj -c Release -r win-x64 --self-contained true
```

## 数据来源与隐私

- 程序仅在本地运行，网络请求仅使用你自己的 Codex Token 直连 OpenAI ChatGPT 用量接口（`chatgpt.com/backend-api/wham/usage`，以及重置次数与 profile 接口）。
- Token 从 `%USERPROFILE%\.codex\auth.json`（或 `%CODEX_HOME%`）读取，仅在内存中使用；可通过 `~/.codex/config.toml` 中的 `chatgpt_base_url` 覆盖接口地址。
- 无遥测、无 Cookie。仅在本地检测 `codex` 进程是否运行以调整刷新频率；仅读取 `%USERPROFILE%\.codex\sessions`（或 `%CODEX_HOME%\sessions`）中的聚合 Token 计数用于补全热力图历史。
- 日志位置：`%TEMP%\CodexQuota.log`；快照位置：`%LOCALAPPDATA%\CodexQuota\usage-snapshots.json`。

## 许可证

MIT，详见 [LICENSE](LICENSE)。上游项目：[JulienMaille/CodexQuota](https://github.com/JulienMaille/CodexQuota) / [zioder/TaskbarQuota](https://github.com/zioder/TaskbarQuota)。
