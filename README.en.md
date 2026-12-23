# CodexQuota (Compact Taskbar Branch)

[中文](README.md) | English

A native Windows taskbar widget showing your Codex usage quota: remaining session and weekly percentage, reset countdowns, and credits, drawn as a WinUI tile next to the system tray. Click the tile for a flyout with per-meter bars, reset credits, and appearance toggles.

This branch (`compact-taskbar-widget`) is based on [JulienMaille/CodexQuota](https://github.com/JulienMaille/CodexQuota) commit `3e1822713f2f7d1b4a3124b2f485324c5fcdf070` (originally forked from [TaskbarQuota](https://github.com/zioder/TaskbarQuota), MIT), with a compact layout tuned for tight Windows taskbars.

## Changes in this branch

Scoped strictly to the taskbar tile (`WidgetSummary.xaml` and `WidgetSummary.xaml.cs`). **The flyout panel wording, time format, quota math, refresh, color coding, and gap-avoidance logic are unchanged:**

- Fits with progress bars enabled on crowded taskbars: at 144 DPI (150% scaling), physical width drops from ~**504 px** to ~**351 px** (234 logical px).
- Drops the `"Credits"` / `"额度"` and `"Resets"` / `"重置"` text labels while keeping the numeric values (e.g. `1,740.7`, `1 3d1h`).
- Formats taskbar countdowns compactly without spaces (e.g. `3d19h`, `5h20m`). Urgency coloring continues to parse the original spaced `ResetDescription`.
- Shares the exact compact text between rendering and width measurement, keeping the 3-digit percent width floor to avoid clipping.
- Only adds group Grid columns whose width is `> 0`, so empty columns no longer contribute dead `ColumnSpacing`.
- Tightens `Root.Padding` (`4,3` → `3,3`) and `PanelColumnSpacing` (`5` → `4`).

## Screenshots

### Compact taskbar tile (this branch)

![CodexQuota compact taskbar widget](docs/screenshots/compact-taskbar.png)

### Upstream screenshots

![CodexQuota widget in the Windows taskbar](docs/screenshots/taskbar.png)

![CodexQuota usage flyout](docs/screenshots/flyout.png)

## Features

- Taskbar tile next to the notification area: remaining quota with progress bar and reset countdown, switching to the exact local time when a reset is within 24 hours (toggleable).
- Flyout on click: plan + email, per-meter bars (session, weekly, monthly, model, credits), reset countdowns, credit balance, oldest reset-credit expiry.
- Profile activity heatmap in the flyout: a GitHub-style grid of daily token squares spanning 22 weeks, with the low-density history filled from local session journals (server data stays authoritative where both exist).
- Persistent toggles in the flyout (`HKCU\Software\CodexQuota`): icon, progress bars, colored percent (amber at 50% remaining or less, red at 20% or less).
- Tray menu: Move, Reset position, Refresh, Quit.
- Auto-send: When the session limit resets the app presses Codex's send button once to submit whatever prompt you already typed in the chat. One-shot: disarms after firing.
- Auto-starts at logon.

## Install

Download upstream `CodexQuotaSetup-<version>-x64.exe` (`-arm64` for ARM Windows) from the [Releases page](https://github.com/JulienMaille/CodexQuota/releases). SmartScreen may warn on unsigned builds; choose More info > Run anyway.

Requires `codex login` (or `OPENAI_API_KEY` in `%USERPROFILE%\.codex\auth.json`).

## Build, test, publish

.NET SDK 9.0.x on Windows 11 (or 10 19041+).

```powershell
dotnet build CodexQuota.slnx -c Release
dotnet test CodexQuota.slnx -c Release
dotnet publish src/CodexQuota.App/CodexQuota.App.csproj -c Release -r win-x64 --self-contained true
```

## How it gets data

The app runs on your PC; the only network traffic is a direct call to OpenAI's ChatGPT usage API with your own Codex token (`chatgpt.com/backend-api/wham/usage`, plus the reset-credits and profile endpoints). Token read from `%USERPROFILE%\.codex\auth.json` (or `%CODEX_HOME%`), used in memory only. `chatgpt_base_url` in `~/.codex/config.toml` overrides the endpoint. No telemetry or cookies. The app locally checks whether a `codex` process is running only to choose a faster refresh cadence; process names and details never leave the machine. It also reads local token-count events from `%USERPROFILE%\.codex\sessions` (or `%CODEX_HOME%\sessions`) to fill the days the profile endpoint does not report: that endpoint's window is ~8 weeks, so the 22-week heatmap's older days come from these journals; only aggregated token counts are used, and server buckets stay authoritative where both exist.

Logs to `%TEMP%\CodexQuota.log`; usage snapshots persist to `%LOCALAPPDATA%\CodexQuota\usage-snapshots.json`.

## License

MIT. See [LICENSE](LICENSE). Upstream: [JulienMaille/CodexQuota](https://github.com/JulienMaille/CodexQuota) / [TaskbarQuota](https://github.com/zioder/TaskbarQuota).
