<p align="center">
  <img src="assets/deskpods-icon-512.png" width="160" alt="DeskPods icon">
</p>

<h1 align="center">DeskPods</h1>

<p align="center">
  <img alt="version" src="https://img.shields.io/badge/version-v0.9.2--beta-orange">
  <img alt="platform" src="https://img.shields.io/badge/platform-Windows%2011-0A84FF">
  <img alt="license" src="https://img.shields.io/badge/license-MIT-green">
  <a href="https://github.com/MatanBoo/DeskPods/actions/workflows/build.yml"><img alt="build" src="https://github.com/MatanBoo/DeskPods/actions/workflows/build.yml/badge.svg"></a>
  <a href="https://ko-fi.com/pizzaboo"><img alt="Ko-fi" src="https://img.shields.io/badge/Support%20on-Ko--fi-FF5E5B?logo=ko-fi&logoColor=white"></a>
</p>

<p align="center"><b>Modern frosted glass folders for your Windows 11 desktop.</b></p>

> **Beta:** DeskPods `v0.9.2-beta` is feature-complete but young. It never deletes your files, and one click restores your normal Windows desktop (see [Clean uninstall & emergency restore](#clean-uninstall--emergency-restore)).

## Why I built this

I got tired of how ugly default Windows folders look and how hard it is to put together a clean, modern-looking desktop. I looked around for existing projects that did something like this, and nothing really felt quite like what I wanted — so I built my own, with some help from Grok along the way.

If you run into any bugs or have ideas for new features, I'd love to hear them — feel free to open an [issue](../../issues).

## Screenshots

<p align="center">
  <img src="assets/screenshot-desktop.png" alt="Frosted-glass DeskPods folders on Windows 11 desktop" width="900"><br>
  <sub>Frosted-glass DeskPods folders on Windows 11 desktop</sub>
</p>

<p align="center">
  <img src="assets/screenshot-folder-open.png" alt="Opened folder overlay with smooth background blur" width="900"><br>
  <sub>Opened folder overlay with smooth background blur</sub>
</p>

## Key features

- **Modern frosted glass folders** – tap a folder on your desktop and its apps open in a smooth, translucent glass panel.
- **Real folders, real files** – every DeskPods folder is an ordinary folder on your Desktop. Nothing is hidden away in a database; removing an app from a folder just moves the file back to the desktop.
- **Dual-monitor rubber-band multi-select** – drag a selection box across the desktop (and across both monitors) to select, move or delete many icons and folders at once.
- **Smooth, monitor-synced animations** – hover, open/close and drag animations follow each monitor's refresh rate, or a manual rate from 30 up to **360 Hz**, with ~0 % idle CPU.
- **9 languages with full RTL** – English, Hebrew, Russian, Arabic, Spanish, French, German, Portuguese and Chinese. Hebrew and Arabic switch the whole UI to right-to-left. Follows the Windows display language automatically.
- **Zero external dependencies** – a single `.exe` built on the .NET Framework that already ships with Windows. No installer, no runtime to download.
- **Drag out exactly where you drop** – drag an app out of a folder and it lands right under the mouse, on any monitor. Drop it on another folder and it moves straight into that folder.
- **Offline by default – zero telemetry, no accounts** – DeskPods never connects to the internet unless you click **Check for updates** in *Settings* or turn on **Automatic updates** (off by default; the first-run welcome screen asks). Even then it only contacts `api.github.com/repos/MatanBoo/DeskPods/releases` and GitHub's release downloads, and nothing about you or your PC is sent.

## Requirements

- Windows 11
- .NET Framework 4.8 (already built into Windows 11 – nothing to install)

## Quick start (portable ZIP)

1. Download `DeskPods-v0.9.2-beta.zip` from the [Releases](../../releases) page and extract it to **any writable folder** (for example `Documents\DeskPods`).
2. Run `DeskPods.exe`. On the first start a short welcome screen lets you pick the language and choose whether DeskPods may check GitHub for updates (off by default).
3. Create your first folder, then turn on **Desktop / Host Mode** in *Settings* so your folders appear on the desktop.

DeskPods keeps its settings next to `DeskPods.exe`. If that folder is read-only (for example `C:\Program Files\DeskPods`), it automatically uses `%LOCALAPPDATA%\DeskPods` instead.

## Clean uninstall & emergency restore

DeskPods only changes a few reversible Windows settings (it can hide the normal desktop icons while it draws its own, optionally switch to single-click opening, and optionally start with Windows). You can undo all of it, without deleting a single file or folder:

| Method | What it does |
| --- | --- |
| **Settings → Reset Windows & Uninstall** | Asks for confirmation, then restores the Windows desktop icons and click mode, removes auto-start and stops DeskPods. |
| `DeskPods.exe --uninstall` | The same, from a command line or script (add `--quiet` to skip the final message box). |
| **Tray icon → Exit** | Quits DeskPods; the Windows desktop icons come back automatically. |
| `DeskPods RESTORE desktop.bat` | Emergency button: forces the Windows desktop icons back (`DeskPods.exe --restore-desktop`). |

After that you can simply delete the DeskPods folder. Your DeskPods folders stay on your Desktop as normal Windows folders.

## Transparency & security note

DeskPods is open source so you don't have to trust a binary – you can read every line and build it yourself.

- **Why does Windows SmartScreen warn me?** SmartScreen flags any `.exe` that is not signed with a paid code-signing certificate and doesn't yet have download reputation. DeskPods is an unsigned hobby project, so you will see *"Windows protected your PC"*. Click **More info → Run anyway** if you trust the source, or build the exe yourself (below).
- **Why does it use low-level mouse and keyboard hooks?** Windows has no API for "select several desktop icons with a rubber band that spans two monitors" or "right-click the empty desktop". DeskPods installs a low-level mouse hook to see clicks and drags on the *desktop only*, and a keyboard hook that reacts **only** to `Esc` and `Delete`, and only while a desktop selection exists. Nothing is logged, recorded or stored, and there is **zero network access** (you can confirm this with a firewall or by searching the source for `System.Net`). The code is in [`src/DeskMouse.cs`](src/DeskMouse.cs).
- **Build it yourself and compare:** the whole app is ten C# files in [`src/`](src). Run `build.ps1` (below) and audit anything you like.

## Build from source

No Visual Studio or SDK needed – only the C# compiler that ships with Windows:

```powershell
git clone <this repo>
cd DeskPods
powershell -ExecutionPolicy Bypass -File build.ps1
.\DeskPods.exe --selftest    # optional: runs the built-in self-test suite
```

`build.ps1` writes `DeskPods.exe` (use `-Out MyName.exe` for a different file name).

## Supported languages

English · עברית (Hebrew, RTL) · Русский · العربية (Arabic, RTL) · Español · Français · Deutsch · Português · 中文

Pick one in *Settings → Language*, or leave it on *Auto* to follow Windows.

## Support

DeskPods is free and open source. If you enjoy using it and want to support development, you can buy me a coffee on [Ko-fi](https://ko-fi.com/pizzaboo).

## License

[MIT](LICENSE) © 2026 Matan Agai
