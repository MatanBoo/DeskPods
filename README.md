<p align="center">
  <img src="assets/deskpods-icon-512.png" width="160" alt="DeskPods icon">
</p>

<h1 align="center">DeskPods</h1>

<p align="center">
  <img alt="version" src="https://img.shields.io/badge/version-v0.14.6--beta-orange">
  <img alt="platform" src="https://img.shields.io/badge/platform-Windows%2011-0A84FF">
  <img alt="license" src="https://img.shields.io/badge/license-GPL--3.0-blue">
  <a href="https://github.com/MatanBoo/DeskPods/actions/workflows/build.yml"><img alt="build" src="https://github.com/MatanBoo/DeskPods/actions/workflows/build.yml/badge.svg"></a>
  <a href="https://ko-fi.com/pizzaboo"><img alt="Ko-fi" src="https://img.shields.io/badge/Support%20on-Ko--fi-FF5E5B?logo=ko-fi&logoColor=white"></a>
  <a href="https://x.com/MatanBoo1"><img alt="X (Twitter)" src="https://img.shields.io/badge/Follow-%40MatanBoo1-000000?logo=x&logoColor=white"></a>
</p>

<p align="center"><b>Your desktop, finally clean.</b></p>

<p align="center"><a href="https://github.com/MatanBoo/DeskPods/releases/latest/download/DeskPods-Setup.exe"><b>⬇️ Download DeskPods – one-click installer (always the latest version)</b></a><br><sub><a href="https://github.com/MatanBoo/DeskPods/releases/latest/download/DeskPods-Setup.exe">https://github.com/MatanBoo/DeskPods/releases/latest/download/DeskPods-Setup.exe</a><br>Windows 11 · no admin rights needed · portable ZIP on the <a href="../../releases/latest">Releases</a> page · news &amp; updates on X: <a href="https://x.com/MatanBoo1">@MatanBoo1</a> · <a href="CODE_SIGNING_POLICY.md">Code signing policy</a></sub></p>

<p align="center"><img src="docs/deskpods-demo.gif" alt="DeskPods in action" width="720"></p>

<p align="center"><b>Featherweight:</b> ~0% CPU while idle · ~22–37 MB of RAM (without widgets, folders only) · one small native <code>.exe</code> (no Electron, no hidden browser)</p>

> **Beta:** DeskPods `v0.14.6-beta` is feature-complete but young. It never deletes your files, and one click restores your normal Windows desktop (see [Clean uninstall & emergency restore](#clean-uninstall--emergency-restore)).

> ✅ **Microsoft reviewed DeskPods and confirmed it's not malware.** The builds aren't code-signed yet, so Windows SmartScreen may still show *"Windows protected your PC"* – click **More info → Run anyway**. Code signing through SignPath Foundation is in progress.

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

- **Games folder (new, optional)** – turn it on in the welcome screen or in *Settings → Games* and DeskPods gathers your installed games (Steam, Epic, GOG, EA, Ubisoft, Battle.net, Riot, Rockstar, Xbox and more) into one folder. Click a game for a details window with its picture, play time and a Play button, and sort by **name** or **recently played**.
- **Game Mode (new)** – while a game is running, DeskPods goes quiet: your icons and folders stay on the desktop, but in a lite look with no blur, glow or animations, and background work pauses until you stop playing. Turn it on or off in *Settings → Games*; an optional **Hide icons while a game is full screen** setting hides them completely instead.
- **All folders view (new)** – see every folder on one page, select several and edit, rename (with automatic numbering) or arrange them in one go. The *My folders* sections in Settings can be collapsed.
- **Smoother everything (new)** – smooth scrolling, the refresh-rate setting now drives every animation, and the blue drop square follows the mouse on every frame (even at 144 Hz and above).
- **Safer folder delete (new)** – deleting a folder gives your real files back on the desktop, right where the folder was, and sends only its shortcuts to the Recycle Bin. A new folder shows up instantly.
- **Recycle Bin (new)** – open it from the desktop menu or pin it as a tile. DeskPods never empties it for you.
- **Nested folders** – drag a folder onto another folder, which scales up with a highlight ring and a **+** badge, or create a subfolder inside an open folder. Nesting has no depth limit. The Back arrow and clickable breadcrumbs step back one level, and a click on the desktop returns straight to the desktop from any depth.
- **Barely uses your PC** – measured on a real Windows 11 desktop: the idle desktop process sits at **~0% CPU** and **~22–37 MB of RAM** in Task Manager, measured without widgets, with folders only. The small watchdog next to it uses about **3.7 MB**. See [Resource usage](#resource-usage).
- **Fast cold start** – your folders appear on the desktop right away; their popup windows, the Desktop scan and the sync warm up quietly in the background, and .NET multi-core JIT (a tiny `deskpods-startup.profile` file next to `DeskPods.exe`) compiles the startup code in parallel from the second start on.
- **Instant folder open & close** – the backdrop is captured in the background the moment you press a folder, so the animation starts ~10 ms after the click (open ~170 ms, close ~120 ms), with no live full-screen blur.
- **Smooth on mixed-refresh-rate monitors** – animations stay smooth on every screen even when you mix, for example, a 144 Hz and a 75 Hz display.
- **Type to search inside a folder** – open a folder and just type (Hebrew, English and any other language). A floating search bubble appears above the folder card; **Enter** launches the top match, **Esc** clears the search and closes it.
- **Smart Sort** – order the apps in a folder **A–Z** or by **Most Used**, from Settings or the right-click menu.
- **Custom folder colors & symbols** – pick any color with the full hue / saturation / brightness picker (or a **#RRGGBB** code) and one of 24 folder symbols, with an instant live preview on the desktop.
- **Export / Import settings** – back up your settings to a single file and restore them any time.
- **Modern frosted glass folders** – tap a folder on your desktop and its apps open in a smooth, translucent glass panel.
- **Real folders, real files (alongside normal folders)** – every DeskPods folder is a completely ordinary Windows folder on your Desktop (nothing is hidden in a database, and removing an app just moves it back to the desktop). You can also keep and open regular Windows folders without the frosted-glass effect right alongside your DeskPods folders.
- **Dual-monitor rubber-band multi-select** – drag a selection box across the desktop (and across both monitors) to select, move or delete many icons and folders at once.
- **Smooth, monitor-synced animations** – hover, open/close and drag animations follow each monitor's refresh rate, or a manual rate from 30 up to **360 Hz**, with ~0 % idle CPU.
- **9 languages with full RTL** – English, Hebrew, Russian, Arabic, Spanish, French, German, Portuguese and Chinese. Hebrew and Arabic switch the whole UI to right-to-left. Follows the Windows display language automatically.
- **Zero external dependencies** – a single `.exe` built on the .NET Framework that already ships with Windows. No installer, no runtime to download.
- **Drag out exactly where you drop** – drag an app out of a folder and it lands right under the mouse, on any monitor. Drop it on another folder and it moves straight into that folder.
- **"Update succeeded" notice + What's new** – after an update DeskPods opens as usual and shows a small notice in your accent color, with an **Info** button (what's new, plus a button to this GitHub page) and a **Welcome** button that reopens the setup screen. The same welcome screen is also one click away at the very bottom of *Settings* (**Open welcome screen**), and anything you change there (language, accent color, automatic updates) shows up in *Settings* right away.
- **Offline by default – zero telemetry, no accounts** – No telemetry, no analytics, no ads, no account, and no DeskPods server. A fresh install does not connect to the internet. Updates, optional widgets, the Widget Store, and missing Steam game art connect only when you use them. The full list is the [Privacy Policy](PRIVACY.md).

## Resource usage

DeskPods is built to stay out of your way. These are real numbers from the author's Windows 11 PC, sampled while idle, without widgets and with folders only. RAM is the amount Task Manager shows:

| Process | CPU while idle | RAM (Task Manager) |
| --- | --- | --- |
| `DeskPods.exe --host` (draws your folders and desktop) | **~0%** | **~22–37 MB**, without widgets, folders only |
| `DeskPods.exe --guard` (tiny safety watchdog) | **0%** | **~3.7 MB** |

Why so light? DeskPods is a native .NET Framework 4.8 app (WPF + WinForms/GDI+) that already ships with Windows: no Electron, no Chromium, no bundled runtime and no background services. When nothing moves, nothing redraws – animations only run while you hover, drag or open a folder.

Faster at every start: DeskPods shows your folders first and loads everything else after, in the background. .NET reuses the same startup recipe on the next start through the standard .NET multi-core JIT profile (`deskpods-startup.profile`, a few KB, stored next to the app; deleting it is harmless).

## Changelog

- **v0.14.6-beta** – nested folders with drag-to-nest, Back and breadcrumbs, and a desktop click that returns from any depth, plus much lower Task Manager memory (~22–37 MB instead of ~60–70 MB) and faster, smoother desktop folder tiles.
- **v0.14.5-beta** – the 8 feature modules now live in separate DLL files under `modules\`, `DeskPods.exe` is smaller, and turning off or deleting a module keeps its code from loading until Repair or Install from GitHub.
- **v0.14.4-beta** – modules you can turn off, delete, or reinstall, Verify and Repair, About buttons for the widgets and app folders, and automatic internet labels on widgets.
- **v0.14.3-beta** – search inside the app, a full-window settings screen with sliding categories, and a fix for pages jumping back to the top.
- **v0.14.2-beta** – much lower idle memory use, 9 stability and resource-leak fixes, and lighter background work, with the same look and behavior.
- **v0.14.1-beta** – widget store inside the app, community widget downloads, add or delete any widget, and Steam friends online without an API key.
- **v0.14.0-beta** – calendar holidays and your own special days, camera and microphone widget, large Steam widget, 12 new widgets, and a version picker.
- **v0.13.7-beta** – desktop widgets, widget store, locked folders, and world clocks.
- **v0.10.0-beta** – Games folder with a details window and sorting, Game Mode (lite, no-effects icons while you play), optional *Hide icons while a game is full screen*, All folders view with bulk edit, rename numbering and arrange, collapsible *My folders* sections, smooth scrolling, refresh rate for all animations, a smoother drag square, instant new folders, safer folder delete (files back on the desktop, shortcuts to the Recycle Bin), Recycle Bin menu item and tile, lower idle RAM, and a fix for the settings page jumping back to the top.
- **v0.9.5-beta** – type-to-search inside a folder, Smart Sort, custom folder colors and symbols, settings export/import, smooth mixed-refresh-rate animations, one-click installer with Repair and Complete Uninstall.
- Older versions: see [Releases](https://github.com/MatanBoo/DeskPods/releases).

## Requirements

- Windows 11
- .NET Framework 4.8 (already built into Windows 11 – nothing to install)

## Quick start

### Option 1 – One-click installer (recommended)

1. Download [**DeskPods-Setup.exe**](https://github.com/MatanBoo/DeskPods/releases/latest/download/DeskPods-Setup.exe) – this link always gives you the newest version – and double-click it.
2. Click **Install DeskPods**. It installs for **your user only** into `%LOCALAPPDATA%\DeskPods` – **no administrator rights and no UAC prompt**. You can choose *Start DeskPods with Windows* (on by default) and an optional desktop shortcut; it adds a Start Menu shortcut and an entry in *Windows Settings → Apps → Installed apps*.
3. Already installed? Run `DeskPods-Setup.exe` again: the window then offers **Update / Repair** (closes a running DeskPods, puts a fresh, verified copy of the program in place, refreshes the shortcuts and Windows entries, keeps your settings and folders) and a red **Uninstall Completely** button.
4. To remove it: click **Uninstall Completely** in the installer, or use *Settings → Apps → DeskPods → Uninstall* (or `DeskPods-Setup.exe --uninstall`). It first gives you back your normal Windows desktop, then removes DeskPods. **Remove all app files and settings** is on by default and deletes the whole DeskPods folder, so nothing is left behind; switch it off to keep your settings. Your own files and the folders on your Desktop are never touched.

The installer is a single file with `DeskPods.exe` inside (checked against its SHA-256 before it is written). Like the app, it is not code-signed yet (free signing through SignPath Foundation is being set up, see the [Code signing policy](CODE_SIGNING_POLICY.md)), so SmartScreen may say *"Windows protected your PC"* – click **More info → Run anyway** (see [Transparency & security note](#transparency--security-note)). Its source is in [`installer/DeskPodsSetup`](installer/DeskPodsSetup); unattended mode: `DeskPods-Setup.exe --silent [--no-startup] [--desktop-shortcut] [--no-launch] [--dir "C:\path"]` (uninstall: `--uninstall --silent [--remove-data]`).

### Option 2 – Portable ZIP

1. Download `DeskPods-v0.14.6-beta.zip` from the [Releases](../../releases) page and extract it to **any writable folder** (for example `Documents\DeskPods`).
2. Run `DeskPods.exe`. On the first start a short welcome screen explains DeskPods and lets you pick the language, your accent color, and whether DeskPods may check GitHub for updates (off by default).
3. Create your first folder, then turn on **Desktop / Host Mode** in *Settings* so your folders appear on the desktop.

DeskPods keeps its settings next to `DeskPods.exe`. If that folder is read-only (for example `C:\Program Files\DeskPods`), it automatically uses `%LOCALAPPDATA%\DeskPods` instead.

### Option 3 – Scoop (community bucket)

If you use [Scoop](https://scoop.sh/), DeskPods is also available through the community-maintained [`kiro5678/kirobucket`](https://github.com/kiro5678/kirobucket) bucket (downloads the official portable ZIP from this repo's Releases):

```powershell
scoop bucket add kirobucket https://github.com/kiro5678/kirobucket
scoop install kirobucket/DeskPods
```

> **Note:** This bucket is maintained by a third party, not by the DeskPods author.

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

- **Why does Windows SmartScreen or my antivirus warn me?** The current beta builds are not code-signed yet. SmartScreen flags any `.exe` that has no code-signing certificate and not much download reputation, so you will see *"Windows protected your PC"*. For the same reason, a few antivirus engines on VirusTotal may flag the files with generic, heuristic detections; these are false positives triggered by a small, new, unsigned program that uses desktop mouse hooks (explained below). Click **More info → Run anyway** if you trust the source, or build the exe yourself (below).
- **Code signing is on the way:** DeskPods has applied for free open-source code signing through [SignPath Foundation](https://signpath.org/). Once approved, every release will be signed by GitHub Actions straight from this public repository. See the [Code signing policy](CODE_SIGNING_POLICY.md).
- **Check that your download is genuine:** every release and every [GitHub Actions build](https://github.com/MatanBoo/DeskPods/actions/workflows/build.yml) comes with `SHA256SUMS.txt`. Run `Get-FileHash .\DeskPods-Setup.exe -Algorithm SHA256` in PowerShell and compare the result with that file. With the [GitHub CLI](https://cli.github.com/), `gh attestation verify DeskPods-Setup.exe --repo MatanBoo/DeskPods` shows the workflow run and commit that built it.
- **Why does it use low-level mouse and keyboard hooks?** Windows has no API for "select several desktop icons with a rubber band that spans two monitors" or "right-click the empty desktop". DeskPods installs a low-level mouse hook to see clicks and drags on the *desktop only*, and a keyboard hook that reacts **only** to `Esc` and `Delete`, and only while a desktop selection exists. Nothing is logged, recorded or stored. The code is in [`src/DeskMouse.cs`](src/DeskMouse.cs).
- **Does it go online?** Offline by default: no telemetry, no analytics, no ads, no account, and no DeskPods server. A connection is made only when you use an optional feature (update check, a widget, the Widget Store, or missing Steam game art). Every address is listed in the [Privacy Policy](PRIVACY.md), and you can search [`src/`](src) for `System.Net` to confirm.
- **Build it yourself and compare:** the whole app is 24 C# files in [`src/`](src). Run `build.ps1` (below) and audit anything you like.

## Build from source

No Visual Studio or SDK needed – only the C# compiler that ships with Windows:

```powershell
git clone <this repo>
cd DeskPods
powershell -ExecutionPolicy Bypass -File build.ps1
.\DeskPods.exe --selftest    # optional: runs the built-in self-test suite
```

`build.ps1` writes `DeskPods.exe` (use `-Out MyName.exe` for a different file name). The installer is built with `installer\DeskPodsSetup\build-installer.ps1 -Exe .\DeskPods.exe`, and `package.ps1 -Exe .\DeskPods.exe -Setup .\DeskPods-Setup.exe` creates the portable ZIP and `SHA256SUMS.txt`, exactly like the [GitHub Actions workflow](.github/workflows/build.yml) that builds and tests every release.

## Supported languages

English · עברית (Hebrew, RTL) · Русский · العربية (Arabic, RTL) · Español · Français · Deutsch · Português · 中文

Pick one in *Settings → Language*, or leave it on *Auto* to follow Windows.

## Support

DeskPods is free and open source. If you enjoy using it and want to support development, you can buy me a coffee on [Ko-fi](https://ko-fi.com/pizzaboo).

Follow the project's news and updates on X: [@MatanBoo1](https://x.com/MatanBoo1).

## Code signing policy

Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/) (application pending approval; until then, builds are unsigned). Release binaries are built only by GitHub Actions from this repository. Team roles and how to verify a download are in [CODE_SIGNING_POLICY.md](CODE_SIGNING_POLICY.md). What the app contacts is in the [Privacy Policy](PRIVACY.md) (the signing policy's [privacy section](CODE_SIGNING_POLICY.md#privacy-policy) points there too).

## Credits / third-party

- Liquid-glass cursor: [Glide](https://github.com/fr4gout/glide) by fr4gout (Naimur Nabil), MIT. DeskPods builds Glide from the pinned source and ships it as an optional module, off by default. See [LICENSE-Glide.txt](LICENSE-Glide.txt).

## License

[GNU General Public License v3.0](LICENSE) © 2026 Matan Agai
