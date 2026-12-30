# Retro Popup

Nostalgic reminder popups for Windows, scheduled from the system tray.

<img src="assets/RetroPopup.png" alt="Retro Popup" width="320">

Retro Popup shows MSN Messenger–style reminder windows on a schedule you define. It runs quietly in the tray and presents each reminder as a per-pixel-alpha window with slide-in/out animation, in one of 48 themes.

## Contents

- [Features](#features)
- [Requirements](#requirements)
- [Getting started](#getting-started)
- [Usage](#usage)
- [Settings](#settings)
- [Themes](#themes)
- [Data and configuration](#data-and-configuration)
- [Development](#development)
- [License](#license)

## Features

| Area | What you get |
|------|--------------|
| **Scheduling** | One-time, daily, interval (with an optional active-hours window) and chained reminders, with second precision |
| **Popup content** | Title, name, message, avatar, sound and placeholders such as `{time}` or `{countdown}` |
| **Actions** | Buttons that open a URL, program, file or folder, snooze, close, or close all |
| **Snooze** | Up to two snooze buttons, global or per reminder, with an optional maximum count |
| **Appearance** | 48 themes, custom colors and fonts, per-reminder overrides and reusable presets |
| **Text fitting** | Long titles, names and button labels shrink to fit; extra actions move to a “+N” menu |
| **Organization** | Tags, filtering, grouping and bulk actions |
| **Transfer** | JSON import and export, with a sharing mode that leaves out personal state and local file paths |
| **Languages** | English, Turkish, German, French and Russian |

## Requirements

- Windows 10 or 11
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) for framework-dependent builds, or the SDK to build from source. The self-contained executable needs neither.

## Getting started

### Build from source

```bash
git clone https://github.com/malisahin89/Retro-Popup-Reminder.git
cd Retro-Popup-Reminder
dotnet run --project src/RetroPopup/RetroPopup.csproj
```

### Publish a self-contained executable

```bash
dotnet publish src/RetroPopup/RetroPopup.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

The result is `publish/RetroPopup.exe`.

### Prebuilt download

The [`build`](https://github.com/malisahin89/Retro-Popup-Reminder/tree/build) branch holds a prebuilt, self-contained build of version 1.0.0 (source commit `b87c60f`) as [`RetroPopup.zip`](https://github.com/malisahin89/Retro-Popup-Reminder/raw/build/RetroPopup.zip). Unzip it and run `RetroPopup.exe`.

| File | Size (bytes) | MD5 |
|------|--------------|-----|
| `RetroPopup.zip` | 66,640,775 | `F7EED377E36CAED9E3892E2393EEF772` |
| `RetroPopup.exe` | 163,909,350 | `87810883A4A744E3E7BDA987E4073F19` |

```powershell
Get-FileHash .\RetroPopup.zip -Algorithm MD5
```

## Usage

Running `RetroPopup.exe` opens **Settings**. Closing the window leaves the app in the tray; double-click the tray icon to reopen it. Only one instance runs at a time.

The tray menu offers Settings, Reminders, Test Now, Quick reminder, Pause all reminders, Start with Windows and Exit.

| Argument | Effect |
|----------|--------|
| `--tray` | Start silently in the tray (used by Windows startup) |
| `--settings` | Open Settings on start |
| `--uninstall` | Run the uninstaller |

### Schedules

| Type | Behavior |
|------|----------|
| **One-time** | Fires once at a date and time |
| **Daily** | Fires at one or more times on the selected days |
| **Interval** | Repeats every N units, optionally only within active hours |
| **Chained** | Fires after another reminder: any or all sources, with a delay counted from when the popup opens, closes, has its action clicked, or reopens after snooze |

All times are local system time. Resuming after a pause does not replay missed recurring reminders.

### Safety

Reminders can be imported from files, so the app asks for confirmation before running a program and before opening targets that are not known to be harmless, including network paths.

## Settings

### Global settings

| General | Texts |
|---------|-------|
| ![General](readme/pages/01-general.png) | ![Texts](readme/pages/02-texts.png) |

| Colors | Media and sound |
|--------|-----------------|
| ![Colors](readme/pages/03-colors.png) | ![Media and sound](readme/pages/04-media-sound.png) |

| Behavior | Application |
|----------|-------------|
| ![Behavior](readme/pages/05-behavior.png) | ![Application](readme/pages/17-application.png) |

### Reminders

| List | Filters and bulk actions |
|------|--------------------------|
| ![Reminder list](readme/pages/06-reminders.png) | ![More options](readme/pages/07-reminders-more-options.png) |

<details>
<summary>Reminder editor screenshots</summary>

| Content | One-time |
|---------|----------|
| ![Content](readme/pages/08-reminder-content.png) | ![One-time](readme/pages/09-reminder-timing-one-time.png) |

| Daily | Interval |
|-------|----------|
| ![Daily](readme/pages/10-reminder-timing-daily.png) | ![Interval](readme/pages/11-reminder-timing-interval.png) |

| Chained | Appearance |
|---------|------------|
| ![Chained](readme/pages/12-reminder-timing-chained.png) | ![Appearance](readme/pages/13-reminder-appearance.png) |

| Sound, avatar and presets | Snooze |
|---------------------------|--------|
| ![Sound, avatar and presets](readme/pages/14-reminder-appearance-more.png) | ![Snooze](readme/pages/15-reminder-snooze.png) |

| Actions | |
|---------|-|
| ![Actions](readme/pages/16-reminder-actions.png) | |

</details>

## Themes

All themes are drawn in code. They evoke their namesakes through color, layout and shape, without logos or proprietary fonts. See the [theme notes](readme/theme-report.md) for details.

### Windows and messaging

| | | |
|:-:|:-:|:-:|
| ![Classic MSN](readme/themes/01-classic-msn.png)<br>Classic MSN | ![Windows XP](readme/themes/02-windows-xp.png)<br>Windows XP | ![Windows Vista](readme/themes/03-windows-vista.png)<br>Windows Vista |
| ![Windows 7](readme/themes/04-windows-7.png)<br>Windows 7 | ![Windows 8](readme/themes/05-windows-8.png)<br>Windows 8 | ![Windows 10](readme/themes/06-windows-10.png)<br>Windows 10 |
| ![Glass Aero](readme/themes/07-glass-aero.png)<br>Glass Aero | ![Windows 95](readme/themes/08-windows-95.png)<br>Windows 95 | ![Windows 11](readme/themes/09-windows-11.png)<br>Windows 11 |

### Modern and ambient

| | | |
|:-:|:-:|:-:|
| ![Dark](readme/themes/10-dark.png)<br>Dark | ![Terminal](readme/themes/11-terminal.png)<br>Terminal | ![Neon](readme/themes/12-neon.png)<br>Neon |
| ![Sticky Note](readme/themes/13-sticky-note.png)<br>Sticky Note | ![Pixel](readme/themes/14-pixel.png)<br>Pixel | ![Sunset](readme/themes/15-sunset.png)<br>Sunset |

### Games

| | | |
|:-:|:-:|:-:|
| ![Minecraft](readme/themes/16-minecraft.png)<br>Minecraft | ![CS2](readme/themes/17-cs2.png)<br>CS2 | ![PUBG](readme/themes/18-pubg.png)<br>PUBG |
| ![Dota 2](readme/themes/19-dota-2.png)<br>Dota 2 | ![Metin2](readme/themes/20-metin2.png)<br>Metin2 | ![Fortnite](readme/themes/21-fortnite.png)<br>Fortnite |
| ![Valorant](readme/themes/22-valorant.png)<br>Valorant | ![League of Legends](readme/themes/23-league-of-legends.png)<br>League of Legends | ![Among Us](readme/themes/24-among-us.png)<br>Among Us |
| ![Roblox](readme/themes/25-roblox.png)<br>Roblox | ![Zelda](readme/themes/26-zelda.png)<br>Zelda | ![Pokemon](readme/themes/27-pokemon.png)<br>Pokemon |
| ![Elden Ring](readme/themes/28-elden-ring.png)<br>Elden Ring | ![Cyberpunk](readme/themes/29-cyberpunk.png)<br>Cyberpunk | ![GTA](readme/themes/30-gta.png)<br>GTA |

### Classic systems and software

| | | |
|:-:|:-:|:-:|
| ![Windows 98](readme/themes/31-windows-98.png)<br>Windows 98 | ![Windows ME](readme/themes/32-windows-me.png)<br>Windows ME | ![macOS Aqua](readme/themes/33-macos-aqua.png)<br>macOS Aqua |
| ![Classic Mac](readme/themes/34-classic-mac.png)<br>Classic Mac | ![Amiga](readme/themes/35-amiga.png)<br>Amiga | ![ICQ](readme/themes/36-icq.png)<br>ICQ |
| ![Winamp](readme/themes/37-winamp.png)<br>Winamp | ![Game Boy](readme/themes/38-game-boy.png)<br>Game Boy | ![NES](readme/themes/39-nes.png)<br>NES |

### Styles

| | | |
|:-:|:-:|:-:|
| ![Vaporwave](readme/themes/40-vaporwave.png)<br>Vaporwave | ![Synthwave](readme/themes/41-synthwave.png)<br>Synthwave | ![Paper](readme/themes/42-paper.png)<br>Paper |
| ![Blueprint](readme/themes/43-blueprint.png)<br>Blueprint | ![Matrix](readme/themes/44-matrix.png)<br>Matrix | ![Retro CRT](readme/themes/45-retro-crt.png)<br>Retro CRT |
| ![Pastel](readme/themes/46-pastel.png)<br>Pastel | ![Glassmorphism](readme/themes/47-glassmorphism.png)<br>Glassmorphism | ![Brutalist](readme/themes/48-brutalist.png)<br>Brutalist |

Product and game names belong to their respective owners. This project is not affiliated with or endorsed by them.

## Data and configuration

User data is stored in `%APPDATA%\RetroPopup`:

| File | Contents |
|------|----------|
| `popup-config.json` | Global appearance, sound, avatar and language |
| `reminders.json` | Reminders and related settings such as tags, presets, snooze and pause |

A file that cannot be read is backed up next to the original with a `.bozuk` suffix.

### Uninstall

Use **Settings → Application → Uninstall RetroPopup**, run `uninstall.bat`, or pass `--uninstall`. This stops the app and removes its startup entry, registry keys and data folders. Delete the executable and the batch file yourself afterwards.

## Development

```bash
dotnet build RetroPopup.slnx
dotnet test src/RetroPopup.Tests
```

```
RetroPopup/
├── src/
│   ├── RetroPopup/
│   │   ├── Models/        # Reminders, schedules, chains and themes
│   │   ├── Services/      # Scheduler, storage, import/export, placeholders, safety
│   │   ├── Rendering/     # Popup drawing, shared by popups and the live preview
│   │   ├── UI/            # Tray context and settings window
│   │   ├── Properties/    # Localized strings
│   │   └── Program.cs     # Entry point and popup window
│   └── RetroPopup.Tests/  # xUnit tests
├── assets/                # Icon and default avatar
├── readme/                # Screenshots, theme images and theme notes
└── uninstall.bat
```

## License

[MIT](LICENSE) © 2026 Muhammet Ali Şahin

[Repository](https://github.com/malisahin89/Retro-Popup-Reminder) · [Issues](https://github.com/malisahin89/Retro-Popup-Reminder/issues) · [malisahin.com](https://malisahin.com)
