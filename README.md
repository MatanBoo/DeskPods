<p align="center">
  <img src="assets/deskpods-icon-512.png" width="160" alt="DeskPods icon">
</p>

<h1 align="center">DeskPods</h1>

<p align="center">
  <img alt="version" src="https://img.shields.io/badge/version-v0.9.5--beta-orange">
  <img alt="platform" src="https://img.shields.io/badge/platform-Windows%2011-0A84FF">
  <img alt="license" src="https://img.shields.io/badge/license-MIT-green">
  <a href="https://github.com/MatanBoo/DeskPods/actions/workflows/build.yml"><img alt="build" src="https://github.com/MatanBoo/DeskPods/actions/workflows/build.yml/badge.svg"></a>
  <a href="https://ko-fi.com/pizzaboo"><img alt="Ko-fi" src="https://img.shields.io/badge/Support%20on-Ko--fi-FF5E5B?logo=ko-fi&logoColor=white"></a>
  <a href="https://x.com/MatanBoo1"><img alt="X (Twitter)" src="https://img.shields.io/badge/Follow-%40MatanBoo1-000000?logo=x&logoColor=white"></a>
</p>

<p align="center"><b>Modern frosted glass folders for your Windows 11 desktop.</b></p>

<p align="center"><a href="https://github.com/MatanBoo/DeskPods/releases/latest/download/DeskPods-Setup.exe"><b>⬇️ Download DeskPods – one-click installer (always the latest version)</b></a><br><sub><a href="https://github.com/MatanBoo/DeskPods/releases/latest/download/DeskPods-Setup.exe">https://github.com/MatanBoo/DeskPods/releases/latest/download/DeskPods-Setup.exe</a><br>Windows 11 · no admin rights needed · portable ZIP on the <a href="../../releases/latest">Releases</a> page · news &amp; updates on X: <a href="https://x.com/MatanBoo1">@MatanBoo1</a></sub></p>

<p align="center"><a href="https://github.com/MatanBoo/DeskPods/releases/latest/download/deskpods-promo.mp4"><img src="docs/deskpods-demo.gif" alt="DeskPods in action – click to watch the full promo video" width="720"></a><br><sub>▶ <a href="https://github.com/MatanBoo/DeskPods/releases/latest/download/deskpods-promo.mp4">Watch the full 1080p60 promo video with sound</a></sub></p>

<p align="center"><b>Featherweight:</b> ~0% CPU while idle · ~35 MB of RAM · one small native <code>.exe</code> (no Electron, no hidden browser)</p>

> **Beta:** DeskPods `v0.9.5-beta` is feature-complete but young. It never deletes your files, and one click restores your normal Windows desktop (see [Clean uninstall & emergency restore](#clean-uninstall--emergency-restore)).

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

- **Barely uses your PC** – measured on a real Windows 11 desktop (16 threads, two monitors, 8 folders): the idle desktop process sits at **~0% CPU (0.02%)** and **~35 MB of RAM** (working set), and the small watchdog next to it uses about **1.4 MB**. See [Resource usage](#resource-usage).
- **Fast cold start** – your folders appear on the desktop right away; their popup windows, the Desktop scan and the sync warm up quietly in the background, and .NET multi-core JIT (a tiny `deskpods-startup.profile` file next to `DeskPods.exe`) compiles the startup code in parallel from the second start on.
- **Instant folder open & close** – the backdrop is captured in the background the moment you press a folder, so the animation starts ~10 ms after the click (open ~170 ms, close ~120 ms), with no live full-screen blur.
- **Smooth on mixed-refresh-rate monitors** – animations stay smooth on every screen even when you mix, for example, a 144 Hz and a 75 Hz display.
- **Type to search inside a folder** – open a folder and just type (Hebrew, English and any other language). A floating search bubble appears above the folder card; **Enter** launches the top match, **Esc** clears the search and closes it.
- **Smart Sort** – order the apps in a folder **A–Z** or by **Most Used**, from Settings or the right-click menu.
- **Custom folder colors & symbols** – pick any color with the full hue / saturation / brightness picker (or a **#RRGGBB** code) and one of 24 folder symbols, with an instant live preview on the desktop.
- **Export / Import settings** – back up your settings to a single file and restore them any time.
- **Modern frosted glass folders** – tap a folder on your desktop and its apps open in a smooth, translucent glass panel.
- **Real folders, real files** – every DeskPods folder is an ordinary folder on your Desktop. Nothing is hidden away in a database; removing an app from a folder just moves the file back to the desktop.
- **Dual-monitor rubber-band multi-select** – drag a selection box across the desktop (and across both monitors) to select, move or delete many icons and folders at once.
- **Smooth, monitor-synced animations** – hover, open/close and drag animations follow each monitor's refresh rate, or a manual rate from 30 up to **360 Hz**, with ~0 % idle CPU.
- **9 languages with full RTL** – English, Hebrew, Russian, Arabic, Spanish, French, German, Portuguese and Chinese. Hebrew and Arabic switch the whole UI to right-to-left. Follows the Windows display language automatically.
- **Zero external dependencies** – a single `.exe` built on the .NET Framework that already ships with Windows. No installer, no runtime to download.
- **Drag out exactly where you drop** – drag an app out of a folder and it lands right under the mouse, on any monitor. Drop it on another folder and it moves straight into that folder.
- **"Update succeeded" notice + What's new** – after an update DeskPods opens as usual and shows a small notice in your accent color, with an **Info** button (what's new, plus a button to this GitHub page) and a **Welcome** button that reopens the setup screen. The same welcome screen is also one click away at the very bottom of *Settings* (**Open welcome screen**), and anything you change there (language, accent color, automatic updates) shows up in *Settings* right away.
- **Offline by default – zero telemetry, no accounts** – DeskPods never connects to the internet unless you click **Check for updates** in *Settings* or turn on **Automatic updates** (off by default; the first-run welcome screen asks). Even then it only contacts `api.github.com/repos/MatanBoo/DeskPods/releases` and GitHub's release downloads, and nothing about you or your PC is sent.

## Resource usage

DeskPods is built to stay out of your way. These are real numbers read with `Get-Process` on the author's Windows 11 PC (16 threads, two 1080p monitors at 144 Hz and 75 Hz, 8 DeskPods folders, desktop takeover on), sampled while idle:

| Process | CPU while idle | RAM (working set) |
| --- | --- | --- |
| `DeskPods.exe --host` (draws your folders and desktop) | **~0% (0.02%)** | **~35 MB** |
| `DeskPods.exe --guard` (tiny safety watchdog) | **0%** | **~1.4 MB** |

Why so light? DeskPods is a native .NET Framework 4.8 app (WPF + WinForms/GDI+) that already ships with Windows: no Electron, no Chromium, no bundled runtime and no background services. When nothing moves, nothing redraws – animations only run while you hover, drag or open a folder.

Faster at every start: DeskPods shows your folders first and loads everything else after, in the background. .NET reuses the same startup recipe on the next start through the standard .NET multi-core JIT profile (`deskpods-startup.profile`, a few KB, stored next to the app; deleting it is harmless).

## Requirements

- Windows 11
- .NET Framework 4.8 (already built into Windows 11 – nothing to install)

## Quick start

### Option 1 – One-click installer (recommended)

1. Download [**DeskPods-Setup.exe**](https://github.com/MatanBoo/DeskPods/releases/latest/download/DeskPods-Setup.exe) – this link always gives you the newest version – and double-click it.
2. Click **Install DeskPods**. It installs for **your user only** into `%LOCALAPPDATA%\DeskPods` – **no administrator rights and no UAC prompt**. You can choose *Start DeskPods with Windows* (on by default) and an optional desktop shortcut; it adds a Start Menu shortcut and an entry in *Windows Settings → Apps → Installed apps*.
3. Already installed? Run `DeskPods-Setup.exe` again: the window then offers **Update / Repair** (closes a running DeskPods, puts a fresh, verified copy of the program in place, refreshes the shortcuts and Windows entries, keeps your settings and folders) and a red **Uninstall Completely** button.
4. To remove it: click **Uninstall Completely** in the installer, or use *Settings → Apps → DeskPods → Uninstall* (or `DeskPods-Setup.exe --uninstall`). It first gives you back your normal Windows desktop, then removes DeskPods. **Remove all app files and settings** is on by default and deletes the whole DeskPods folder, so nothing is left behind; switch it off to keep your settings. Your own files and the folders on your Desktop are never touched.

The installer is a single file with `DeskPods.exe` inside (checked against its SHA-256 before it is written). It is unsigned like the app, so SmartScreen may say *"Windows protected your PC"* – click **More info → Run anyway** (see [Transparency & security note](#transparency--security-note)). Its source is in [`installer/DeskPodsSetup`](installer/DeskPodsSetup); unattended mode: `DeskPods-Setup.exe --silent [--no-startup] [--desktop-shortcut] [--no-launch] [--dir "C:\path"]` (uninstall: `--uninstall --silent [--remove-data]`).

### Option 2 – Portable ZIP

1. Download `DeskPods-v0.9.5-beta.zip` from the [Releases](../../releases) page and extract it to **any writable folder** (for example `Documents\DeskPods`).
2. Run `DeskPods.exe`. On the first start a short welcome screen explains DeskPods and lets you pick the language, your accent color, and whether DeskPods may check GitHub for updates (off by default).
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
- **Why does it use low-level mouse and keyboard hooks?** Windows has no API for "select several desktop icons with a rubber band that spans two monitors" or "right-click the empty desktop". DeskPods installs a low-level mouse hook to see clicks and drags on the *desktop only*, and a keyboard hook that reacts **only** to `Esc` and `Delete`, and only while a desktop selection exists. Nothing is logged, recorded or stored. The code is in [`src/DeskMouse.cs`](src/DeskMouse.cs).
- **Does it go online?** Offline by default – only [`src/Updater.cs`](src/Updater.cs) uses `System.Net`, and only when you click **Check for updates** or turn on **Automatic updates** (off by default). It talks only to GitHub Releases of this repo and sends nothing about you or your PC (search the source for `System.Net` to confirm).
- **Build it yourself and compare:** the whole app is 14 C# files in [`src/`](src). Run `build.ps1` (below) and audit anything you like.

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

Follow the project's news and updates on X: [@MatanBoo1](https://x.com/MatanBoo1).

## License

[MIT](LICENSE) © 2026 Matan Agai
