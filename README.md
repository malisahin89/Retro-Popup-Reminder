# Retro Popup

Nostalgic retro reminder popups with background tray scheduling for Windows.

<img src="assets/RetroPopup.png" alt="Retro Popup" width="320">

## What it does

Retro Popup is a Windows system-tray application that shows customizable, MSN Messenger–style reminder popups on a schedule you define. It runs silently in the background, wakes up at the right times, and presents each reminder as a layered, per-pixel-alpha window with smooth slide-in/out animations and themeable visuals.

### Key capabilities

| Feature | Description |
|---------|-------------|
| **Three scheduling modes** | One-time (date + time), Daily (selected days × multiple times), Interval (every N minutes/hours with optional active-hours window) |
| **Seven built-in themes** | Classic MSN, Windows XP, Windows Vista, Windows 7, Windows 8, Windows 10, Glass Aero — each with authentic colors, button styles, and glass/gloss effects |
| **Full visual customization** | Colors (primary, secondary, accent, text, message, border), fonts (four independent sizes), corner radius, width/height, opacity, animation speed, display duration, screen corner position |
| **Rich popup content** | Title, sender name, message, action button (opens a URL), custom avatar image, notification sound (WAV/MP3) |
| **Snooze & actions** | Up to two snooze buttons with configurable minutes; action button opens a link |
| **Tray-based workflow** | No main window — double-click tray icon or use right-click menu to open settings, test a popup, pause reminders, or toggle Windows startup |
| **Live preview** | Settings window shows an instant preview that updates as you change any option |
| **Multi-language** | English, Turkish, German, French and Russian UI; language changes apply instantly, popup text follows the configured language |
| **Persistence** | Settings and reminders stored as JSON in `%APPDATA%\RetroPopup`; survives reinstalls and updates |

---

## Requirements

- **OS:** Windows 10/11 (Windows Forms, Win32 layered-window APIs)
- **Runtime:** [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) (or SDK for building)
- **Architecture:** x64 (the published executable is `net8.0-windows`)

---

## Quick start

### Download a prebuilt executable (build branch)

The prebuilt, self-contained single-file executable is stored on the [`build`](https://github.com/malisahin89/Retro-Popup-Reminder/tree/build) branch as `RetroPopup.zip`:

1. Download [`RetroPopup.zip`](https://github.com/malisahin89/Retro-Popup-Reminder/raw/build/RetroPopup.zip).
2. Unzip anywhere and run `RetroPopup.exe`.

**MD5 checksums (v1.0.0):**

| File | Size | MD5 |
|------|------|-----|
| `RetroPopup.zip` | 66.691.065 bytes | `499F71E757DAF55E9DED7B0A20115B85` |
| `RetroPopup.exe` (inside zip) | 163.483.366 bytes | `9F8706B96E9813BDC54D93655493CBC6` |

Verify on Windows PowerShell:

```powershell
Get-FileHash .\RetroPopup.zip -Algorithm MD5
Get-FileHash .\RetroPopup.exe -Algorithm MD5
```

Alternatively, check the [Releases](https://github.com/malisahin89/Retro-Popup-Reminder/releases) page for versioned packages.

Running `RetroPopup.exe` opens **Settings**; pass `--tray` to start silently in the system tray. Double-click the tray icon to reopen Settings at any time.

### Build from source

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0).

```bash
git clone https://github.com/malisahin89/Retro-Popup-Reminder.git
cd Retro-Popup-Reminder

# Restore dependencies
dotnet restore src/RetroPopup/RetroPopup.csproj

# Build (framework-dependent output in bin/Release/net8.0-windows)
dotnet build src/RetroPopup/RetroPopup.csproj -c Release

# Run from source
dotnet run --project src/RetroPopup/RetroPopup.csproj
```

The build output is `src/RetroPopup/bin/Release/net8.0-windows/RetroPopup.exe`.

#### Publish a self-contained single-file executable

To create the standalone `RetroPopup.exe` (no .NET runtime required on the target machine):

```bash
dotnet publish src/RetroPopup/RetroPopup.csproj \
  -c Release \
  -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o publish
```

The result is `publish/RetroPopup.exe` (~156 MB). On Windows PowerShell, run the same command on one line or replace `\` with `` ` ``. To produce a distributable archive:

```bash
zip -j RetroPopup.zip publish/RetroPopup.exe
```

(Or on Windows PowerShell: `Compress-Archive -Path publish\RetroPopup.exe -DestinationPath RetroPopup.zip`.)

---

## Configuration

All user data lives in `%APPDATA%\RetroPopup`:

```
%APPDATA%\RetroPopup\
├── popup-config.json   # Appearance, sounds, avatar, language, theme
└── reminders.json      # All reminders + global snooze/pause settings
```

### Command-line arguments

| Argument | Effect |
|----------|--------|
| `--tray` | Start silently in the tray (used by the Windows-startup shortcut) |
| `--settings` | Open the Settings window immediately |
| `--uninstall` | Create/run `uninstall.bat` next to the exe and exit |

The Windows startup entry uses `--tray`. Running the exe with no arguments opens Settings; launching it again while it is already running signals the existing instance to show Settings.

---

## Settings walkthrough

Open **Settings** from the tray menu (or double-click the tray icon). The sidebar has seven sections:

### General
![General settings tab](readme/general.jpeg)

- **Theme** — pick one of seven presets; colors update instantly.
- **Position** — BottomRight, BottomLeft, TopRight, TopLeft.
- **Corner radius, Width, Height** — scaled automatically to your screen DPI (reference 1920×1080).

### Texts
![Texts settings tab](readme/texts.jpeg)

- **Title, Name, Message, Button text** — used as defaults for new reminders; each reminder can override.

### Colors
![Colors settings tab](readme/colors.jpeg)

- Six color swatches (Primary, Secondary, Accent, Title text, Message text, Border). Click to pick; “Reset to theme colors” reapplies the current theme’s palette.

### Media
![Media and sound settings tab](readme/media-sound.jpeg)

- **Avatar** — enable “Use custom avatar”, pick an image file (PNG/JPG/BMP/GIF), or click “Default” for the built-in queen.jpeg.
- **Sound** — enable “Play notification sound”, pick a WAV/MP3 file, click “Listen” to preview.

### Behavior
![Behavior settings tab](readme/behavior.jpeg)

- **Display seconds** — 0 = stay open until dismissed.
- **Animation speed** — higher = faster slide-in.
- **Opacity** — 0.10–1.00.
- **Font sizes** — independent for Title, Name, Message, Button.

### Reminders
![Reminders settings tab](readme/reminders.jpeg)

- **List** — shows each reminder with next trigger time and schedule summary.
- **Editor** — create/edit reminders with three scheduling modes:
  - **One-time** — pick a date + time.
  - **Daily** — comma-separated times (e.g. `09:00, 13:30`) and checkboxes for days (empty = every day).
  - **Interval** — every N minutes or hours; optionally restrict to an active-hours window (e.g. 09:00–18:00).
- **Per-reminder overrides** — Title, Name, Message, Button text, Action URL, Enabled toggle.
- **Toolbar** — New, Delete, Test (shows the popup immediately with this reminder’s content).

### App
![Application settings tab](readme/application.jpeg)

- **Language** - English / Turkish / German / French / Russian (applies instantly; Cancel restores the previous language).
- **Windows startup** — adds/removes a `Run` key under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` launching `RetroPopup.exe --tray`.
- **Pause all reminders** — suppresses popups without deleting schedules.
- **Global snooze durations** — two values (minutes) used by the snooze buttons on every reminder popup (second = 0 hides it).
- **Uninstall RetroPopup** — asks for confirmation, then launches `uninstall.bat` (creating it next to the exe if needed) and closes the app.

---

## Themes

Seven built-in themes recreate the look of classic messaging and Windows notifications:

| Theme | Preview |
|-------|---------|
| **Classic MSN** | ![Classic MSN theme](readme/classic-msn.jpeg) |
| **Windows XP** | ![Windows XP theme](readme/win-xp.jpeg) |
| **Windows Vista** | ![Windows Vista theme](readme/win-vista.jpeg) |
| **Windows 7** | ![Windows 7 theme](readme/win-7.jpeg) |
| **Windows 8** | ![Windows 8 theme](readme/win-8.jpeg) |
| **Windows 10** | ![Windows 10 theme](readme/win-10.jpeg) |
| **Glass Aero** | ![Glass Aero theme](readme/glass-aero.jpeg) |

---

## Reminder scheduling details

All times are **local system time**.

| Kind | Fields | How next trigger is computed |
|------|--------|------------------------------|
| **OneTime** | `OneTimeAt` (DateTime?) | Returns that exact moment if not yet `Completed`. After showing, `Completed = true`. |
| **Daily** | `Times[]` (HH:mm), `Days[]` (DayOfWeek, empty = all) | Finds the nearest future (day, time) pair matching the selected days. Missed triggers from the past 7 days are caught up once (if `LastTriggeredAt` is older). |
| **Interval** | `IntervalMinutes`, `UseActiveHours`, `ActiveFrom/To`, `Anchor` | Steps forward from `Anchor` (defaults to `LastTriggeredAt` or now) in `IntervalMinutes` increments. If `UseActiveHours`, only triggers whose time-of-day falls in the window are considered. Missed steps are caught up similarly. |

**Snooze** sets `SnoozeUntil` on the reminder; the scheduler respects it as the next trigger regardless of the normal rule.

**Pause** (`ReminderStore.Paused = true`) stops the scheduler entirely. When unpaused, missed recurring triggers are **not** replayed — `LastTriggeredAt` is moved to “now” so only future ones fire.

---

## Project structure

```
RetroPopup/
├── src/
│   └── RetroPopup/
│       ├── Program.cs                      # Entry point, single-instance mutex, PopupForm (layered window)
│       ├── RetroPopup.csproj               # .NET 8 Windows Forms project
│       ├── Models/
│       │   ├── Reminder.cs                 # Reminder data model + ScheduleKind enum
│       │   ├── ReminderSchedule.cs         # Pure schedule math (daily/interval/one-time next-trigger logic)
│       │   └── PopupConfig.cs              # Appearance config + theme preset palettes
│       ├── Services/
│       │   ├── ConfigManager.cs            # PopupConfig load/save (atomic write, legacy migration)
│       │   ├── ReminderStore.cs            # Reminders list + global snooze/pause; JSON persistence
│       │   ├── ReminderScheduler.cs        # Timer-based scheduler (30 s max sleep, sleep/resume, time changes)
│       │   ├── StartupManager.cs           # HKCU Run key for --tray auto-start
│       │   └── NotificationSound.cs        # WAV/MP3 playback via SoundPlayer / MediaPlayer
│       ├── Rendering/
│       │   ├── PopupRenderer.cs            # Shared drawing core: layout, shadow, text and drawing helpers
│       │   ├── PopupRenderer.Themes.cs     # Theme palettes, backgrounds and borders (7 themes)
│       │   ├── PopupRenderer.Content.cs    # Popup content layout, icons and avatar drawing
│       │   └── PopupRenderer.Buttons.cs    # Close, action and snooze button drawing
│       ├── UI/
│       │   ├── TrayApplicationContext.cs   # Tray icon, menu, scheduler host, popup queue
│       │   ├── AppIcon.cs                  # Programmatic icon from embedded resources
│       │   ├── SettingsForm.cs             # Settings window shell, layout and navigation
│       │   ├── SettingsForm.Sections.cs    # General, texts, colors, media, behavior and app sections
│       │   ├── SettingsForm.State.cs       # Language switching, load/collect values, live preview
│       │   ├── SettingsForm.Ui.cs          # Small UI factory helpers
│       │   ├── SettingsForm.Controls.cs    # Custom controls (cards, buttons, swatches, preview panel)
│       │   ├── SettingsForm.Reminders.cs   # Reminder list, list drawing and schedule descriptions
│       │   ├── SettingsForm.ReminderEditor.cs  # Reminder editor UI + language-change draft handling
│       │   ├── SettingsForm.ReminderActions.cs # Save/delete/test reminder + schedule signature
│       │   └── SettingsForm.resx           # Windows Forms designer resources
│       └── Properties/
│           ├── Strings.cs                  # Localization helper
│           ├── Strings.en.resx             # English (default language)
│           ├── Strings.resx                # Neutral fallback strings (Turkish)
│           ├── Strings.tr.resx             # Turkish translations
│           ├── Strings.de.resx             # German translations
│           ├── Strings.fr.resx             # French translations
│           └── Strings.ru.resx             # Russian translations
├── assets/
│   ├── RetroPopup.ico                      # Application icon
│   ├── RetroPopup.png                      # README screenshot
│   └── queen.jpeg                          # Default avatar (embedded resource)
├── readme/                                  # Documentation screenshots (settings tabs and themes)
│   ├── general.webp
│   ├── texts.webp
│   ├── colors.webp
│   ├── media-sound.webp
│   ├── behavior.webp
│   ├── reminders.webp
│   ├── application.webp
│   ├── classic-msn.webp
│   ├── win-xp.webp
│   ├── win-vista.webp
│   ├── win-7.webp
│   ├── win-8.webp
│   ├── win-10.webp
│   └── glass-aero.webp
├── uninstall.bat                           # Standalone uninstaller (also embedded into the exe)
├── RetroPopup.slnx                         # Solution file
├── README.md
└── LICENSE                                 # MIT License
```

---

## Developing

### Prerequisites

- Visual Studio 2022 17.8+ **or** .NET 8 SDK + your favorite editor
- Windows 10/11

### Build & run

```bash
dotnet run --project src/RetroPopup/RetroPopup.csproj
```

### Run tests

There are no automated tests in the repository yet.

### Code style

- C# 12, nullable enabled, implicit usings.
- Formatting: default `dotnet format` rules.
- No external analyzers beyond the SDK defaults.

---

## Distribution

The project produces a **self-contained, single-file** executable when published:

```bash
dotnet publish src/RetroPopup/RetroPopup.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Output: `src/RetroPopup/bin/Release/net8.0-windows/win-x64/publish/RetroPopup.exe` (~25 MB, no .NET runtime required on target machine).

An uninstaller is included in the distribution: `uninstall.bat` is a standalone, double-click batch file that stops `RetroPopup.exe`, removes the `Run` startup entry, registry keys and the `%APPDATA%`, `%LOCALAPPDATA%` and `%TEMP%\.net` RetroPopup folders, then asks you to delete `RetroPopup.exe` and `uninstall.bat` yourself. The exe also writes a copy of `uninstall.bat` next to itself on startup if it is missing (never overwriting an existing file) and offers the same action from **Settings → Application → Uninstall RetroPopup** or via `RetroPopup.exe --uninstall`.

---

## License

MIT License — see [LICENSE](LICENSE).

Copyright © 2026 Muhammet Ali Şahin

---

## Links

- **Repository:** https://github.com/malisahin89/Retro-Popup-Reminder
- **Issues:** https://github.com/malisahin89/Retro-Popup-Reminder/issues
- **Author:** [malisahin.com](https://malisahin.com) · [GitHub](https://github.com/malisahin89)

---

## Acknowledgments

- The **Classic MSN** theme recreates the Messenger 6/7 notification look.
- **Windows XP / Vista / 7 / 8 / 10 / Glass Aero** themes are inspired by each OS’s native notification/toast styling.
- Built-in avatar (`queen.jpeg`) is an embedded resource used as the default.
- Thanks to the .NET team for Windows Forms and the layered-window APIs that make per-pixel alpha possible.

---

I’m aware the themes are of poor quality; I’m unemployed and don’t have the money to afford Claude Pro.