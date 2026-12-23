# CodexQuota（紧凑任务栏分支）

中文 | [English](README.en.md)

原生 Windows 任务栏 Codex 配额组件，在任务栏空间有限的情况下完整保留图标、进度条、百分比、重置倒计时、额度与重置次数。

基于上游 [JulienMaille/CodexQuota](https://github.com/JulienMaille/CodexQuota)（提交 `3e1822713f2f7d1b4a3124b2f485324c5fcdf070`），MIT 协议。

## 效果截图

![CodexQuota 紧凑任务栏组件效果](docs/screenshots/compact-taskbar.png)

![CodexQuota 详情面板（已隐藏邮箱）](docs/screenshots/compact-flyout.png)

## 相比上游的变化

仅改动任务栏组件（`WidgetSummary.xaml`、`WidgetSummary.xaml.cs`），详情面板文案、时间格式、额度计算、刷新、进度条颜色及避让定位逻辑均保持不变：

| 项目 | 变化前 | 变化后 |
| --- | --- | --- |
| 开启进度条时的宽度（144 DPI / 150%） | 约 **504 px** 物理（窄任务栏放不下而隐藏） | 约 **351 px** 物理（234 逻辑 px，可正常显示） |
| 额度 / 重置文字标签 | 显示「额度」「重置」文字 | 去掉文字标签，仅保留数值（如 `1,740.7`、`1 3d1h`） |
| 任务栏倒计时格式 | 带空格与本地化单位（如 `3天 19小时`） | 紧凑无空格英文单位（如 `3d19h`、`5h20m`） |
| 倒计时着色 | 解析带空格的 `ResetDescription` | 仍解析原始带空格的 `ResetDescription`，判断逻辑不变 |
| 空列与列间距 | 每组固定创建 4 列，空列仍占列间距 | 仅创建宽度 `> 0` 的列，消除空列多余间距 |
| 边距与间距 | `Padding="4,3"`、`ColumnSpacing="5"` | `Padding="3,3"`、`ColumnSpacing="4"` |
| 渲染与测量 | 共享文本测量 | 共享同一套紧凑文本测量，保留三位数百分比最小宽度，避免截断 |
| 托盘静默模式 | 仅能注入任务栏底部磁贴 | 新增原生系统托盘图标（`TrayIconHost`）及 `ShowTaskbarWidget` 开关；设为 `0` 时不注入底部磁贴、驻留右下角托盘，左键弹出详情面板，右键可刷新 / 切换显示底部磁贴 / 退出。Windows 11 默认将新托盘图标收进 `^`，可通过拖动或设置 `HKCU\Control Panel\NotifyIconSettings\<id>\IsPromoted = 1` 固定默认显示 |
