<div align="center">
  <img src="src/ScreenReminder.Windows/Assets/ScreenReminder.png" width="96" alt="ScreenReminder" />
  <h1>ScreenReminder</h1>
  <p>A Windows desktop app that reduces continuous screen time with configurable work / rest cycles.</p>
  <p><a href="README.zh-CN.md">简体中文</a> · <strong>English</strong></p>
</div>

## Features

- **Work / rest cycles**: 25 minutes of work and 3 minutes of rest by default; both durations are set in whole minutes.
- **Always-on-top floating countdown**: second-level display, draggable, opacity adjustable from 20% to 100%; the monitor and position are remembered, and fall back to the primary monitor when the display layout changes.
- **Work-ending reminder**: one minute before work mode ends, a semi-transparent notice appears in the exact centre of the screen and disappears after 3 seconds. It stays on top without taking focus, and mouse clicks pass through to the app underneath, so it never interrupts what you are doing.
- **Tray and floating-window menus**: start / pause, reset work time, rest now, delay the next rest (15 min, 30 min, 1 h, 2 h, 4 h, or a custom 1–10080 minutes), settings, exit.
- **Full-screen rest screen**: covers every monitor with a blurred, dimmed desktop and a central countdown.
- **Early unlock**: limited per day (3 by default), requires confirmation; the quota resets on the local date and survives restarts.
- **Rest ends with a manual confirmation**: when the countdown reaches zero the screen stays locked showing `00:00` and the button becomes "进入工作模式" (Enter work mode). Clicking it starts a new work cycle immediately and **does not** consume an unlock.
- **Optional automatic return to work**: "休息结束后自动进入工作模式" (auto-enter work after rest) is off by default; when enabled, reaching zero enters work automatically.
- **Dynamic timing**: requires the option above. After entering work automatically, time is not deducted until the first keyboard / mouse activity.
- **Two lock modes**: Standard (default) and Enhanced (watchdog plus topmost monitoring that restores rest if the main process exits abnormally).
- **Interface language**: on first run a language chooser appears showing Simplified Chinese and English at the same time, each labelled in its own language; afterwards it can be switched at the top right of the settings window, and the UI, tray and floating window switch as soon as you save. Simplified Chinese is the default.
- **About dialog**: both the tray menu and the floating-window menu have an "About" entry showing the version, author, contact and license.
- **Launch at startup**: writes to the current user's `HKCU\...\Run`; no administrator rights required.
- **State persistence**: state is restored after sleep or an app restart, and work mode starts from the beginning after a system reboot; rest follows an absolute UTC deadline, so it never grants a fresh full rest period.
- **Screen lock**: locking the session pauses work timing and resumes it on unlock; rest is never paused by a lock and cannot be ended or bypassed by locking.

## Privacy

- No network access, no account, no data collection or upload.
- Desktop screenshots used for the blur are kept in memory only and released as soon as rest ends; nothing is written to disk.
- Dynamic timing reads only "how long ago the last keyboard / mouse input happened"; no keystroke content is recorded.

## Requirements

- Windows 10 19045 x64 or later (verified on Windows 10 19045 x64).
- The published EXE needs no .NET installation.
- Building from source requires the .NET 10 SDK (10.0.405 or later).

## Build, test and publish

```bash
git clone https://github.com/Howard-66/ScreenReminder.git
cd ScreenReminder

dotnet build ScreenReminder.slnx -c Release
dotnet test  ScreenReminder.slnx
dotnet publish src/ScreenReminder.Windows/ScreenReminder.Windows.csproj -p:PublishProfile=win-x64
```

The publish output is a self-contained single file at `artifacts/win-x64/ScreenReminder.exe` (win-x64, no .NET Runtime needed on the target machine).

## Usage

1. On first run you choose the interface language, then the settings window opens and the timer stays paused; review the settings and click "开始" (Start).
2. While working, the floating window shows the remaining time; drag it to move it, right-click for the menu.
3. When work time runs out, every monitor switches to the rest screen.
4. Before rest ends: "提前解锁" (Early unlock) asks for confirmation and consumes one unlock; the button is disabled when the quota is zero.
5. When the countdown reaches zero: the screen stays locked and the button becomes "进入工作模式"; clicking it starts work timing immediately.
6. With "休息结束后自动进入工作模式" enabled, reaching zero enters work automatically; with dynamic timing also enabled, it waits for the first keyboard / mouse activity.

The button labels above are the Simplified Chinese defaults; switch the interface language to English in the settings window to see them in English.

### Default settings

| Setting | Default |
| --- | --- |
| Work duration | 25 minutes |
| Rest duration | 3 minutes |
| Daily early unlocks | 3 |
| Rest lock mode | Standard |
| Auto-enter work after rest | Off |
| Dynamic timing | Off (can only be checked after the option above is enabled) |
| Floating window opacity | 78% |
| Interface language | Simplified Chinese |
| Launch at Windows startup | Off |

### When settings take effect

- Work / rest durations apply from the next cycle; the current cycle is not modified.
- The lock mode applies to the next rest; the current rest is never upgraded or downgraded mid-way.
- The daily unlock quota applies immediately; remaining unlocks are `max(0, new limit − used today)`.
- Floating window opacity and launch-at-startup apply as soon as you save.
- The interface language applies as soon as you save; the settings window, tray menu and floating window all switch.

## Data files

- `%LocalAppData%\ScreenReminder\settings.json`
- `%LocalAppData%\ScreenReminder\state.json`

Both are written with a temporary file, flush and atomic replace, keeping the most recent valid backup (`.bak`). Delete them to reset to defaults.

## Security boundaries (important)

Standard and Enhanced modes are **standard-user, application-level constraints** — not a Windows security boundary:

- They cannot block Ctrl+Alt+Del, the secure desktop, logoff, shutdown or restart.
- They cannot stop a user from killing both the main process and the watchdog, or from editing the system clock and state files.
- Topmost and foreground enforcement is limited by Windows and is best-effort only.

The project does not change system policies such as `DisableTaskMgr`, and uses no drivers, services, elevation or system-level lock mechanisms. Enhanced mode aims to reduce accidental closes and single-process crashes; it does not promise to be "impossible to bypass".

## Project structure

```text
ScreenReminder.slnx
src/
  ScreenReminder.Core/          # Pure state machine and timing logic (net10.0; no UI, file or Win32 dependencies)
  ScreenReminder.Windows/       # WPF UI, tray, locking, persistence, platform adapters (net10.0-windows)
    Locking/                    # Multi-monitor lock windows, keyboard hook, desktop blur, watchdog
    Localization/               # Chinese and English strings plus the runtime resource dictionary
    Persistence/                # Atomic JSON storage for settings and state
    Platform/                   # Displays, single instance, startup registration, Win32 declarations
    Timing/                     # System clock, input-activity probe, power events
    UI/                         # Floating window, rest window, settings window, tray icon
tests/
  ScreenReminder.Core.Tests/    # xunit unit tests
```

The core state machine `ReminderEngine` never touches windows, files, the registry or system APIs directly, and its clock is injectable, so every timing rule is covered by unit tests.

## Tests

`dotnet test ScreenReminder.slnx` runs 60 unit tests covering:

- Work timing, start / pause / reset, delay accumulation and invalid values.
- Dynamic timing waiting for first activity, and activity-detection failure.
- Entering rest, early-unlock quota consumption, zero quota, daily reset, manual entry after rest expires.
- Restart and sleep recovery, the UTC rest deadline, when settings take effect, and the interface-language setting.
- Session lock pausing work timing, rest unaffected by a lock, and waking while still locked.
- The one-minute work-ending reminder: when it fires, that it fires once per cycle, and that it re-arms after a delay, a reset and in the next cycle.
- Starting a full work cycle after a system reboot, and how a reboot is detected from the boot time.

## Known limitations

- Windows x64 only.
- End-to-end verification was done on a single-monitor Windows 10 19045 x64 machine; multi-monitor, mixed-DPI and 4K setups are implemented as designed but not fully tested.

## Author and contact

- Author: Howard Lau
- Email: xxxxmouse@gmail.com
- GitHub: https://github.com/Howard-66/ScreenReminder

## License

Released under the [MIT License](LICENSE). Copyright (c) 2026 Howard Lau.
