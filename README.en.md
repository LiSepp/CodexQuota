# CodexQuota (Compact Taskbar Branch)

[中文](README.md) | English

A native Windows taskbar Codex quota widget tuned to fit tight taskbars while keeping the icon, progress bars, percentages, reset countdowns, credits, and reset counts.

Based on [JulienMaille/CodexQuota](https://github.com/JulienMaille/CodexQuota) (commit `3e1822713f2f7d1b4a3124b2f485324c5fcdf070`), MIT license.

## Screenshots

![CodexQuota compact taskbar widget](docs/screenshots/compact-taskbar.png)

![CodexQuota usage flyout (email redacted)](docs/screenshots/compact-flyout.png)

## Changes vs. upstream

Scoped strictly to the taskbar tile (`WidgetSummary.xaml`, `WidgetSummary.xaml.cs`). Flyout wording, time format, quota math, refresh, progress bar colors, and taskbar gap-avoidance logic remain unchanged:

| Item | Before | After |
| --- | --- | --- |
| Width with progress bars (144 DPI / 150%) | ~**504 px** physical (hidden when gap is too narrow) | ~**351 px** physical (234 logical px, fits cleanly) |
| Credits / Resets labels | Showed `"Credits"` / `"额度"` and `"Resets"` / `"重置"` | Removed text labels; kept numeric values (e.g. `1,740.7`, `1 3d1h`) |
| Taskbar countdown format | Spaced / localized units (e.g. `3d 19h` / `3天 19小时`) | Compact space-free format (e.g. `3d19h`, `5h20m`) |
| Countdown color coding | Parsed spaced `ResetDescription` | Unchanged (still parses the original spaced `ResetDescription`) |
| Empty columns & spacing | Always added 4 columns per group; empty columns kept spacing | Only adds columns with width `> 0`, removing dead column spacing |
| Padding & spacing | `Padding="4,3"`, `ColumnSpacing="5"` | `Padding="3,3"`, `ColumnSpacing="4"` |
| Render & width measurement | Shared text measurement | Shares the same compact text and keeps the 3-digit percent width floor to avoid clipping |
| Silent tray mode | Only injected a bottom taskbar widget | Added native system tray icon (`TrayIconHost`) and `ShowTaskbarWidget` toggle; when set to `0`, no taskbar widget is injected and the app stays in the system tray. Left-click opens the flyout; right-click offers Refresh / Show taskbar widget / Quit. On Windows 11, drag the icon out of `^` or set `HKCU\Control Panel\NotifyIconSettings\<id>\IsPromoted = 1` to keep it visible by default |
