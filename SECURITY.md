# Security Policy

## Supported versions

| Version | Supported |
| --- | --- |
| `v0.9.x-beta` (latest beta) | :white_check_mark: |
| Older builds | :x: |

DeskPods is a young beta. Security fixes are released as a new beta on the [Releases](https://github.com/MatanBoo/DeskPods/releases) page.

## Offline by default – zero telemetry, no accounts

DeskPods has no telemetry, no analytics and no account. By default it never connects to the internet.

The only network code is the optional update check in [`src/Updater.cs`](src/Updater.cs). It runs only when you:

- click **Check for updates** in *Settings*, or
- turn on **Automatic updates** (off by default; the first-run welcome screen asks). Then DeskPods checks at most once every 12 hours.

When it does run, DeskPods:

- contacts **only** `https://api.github.com/repos/MatanBoo/DeskPods/releases` and the GitHub release download hosts (`github.com/MatanBoo/DeskPods/`, `objects.githubusercontent.com`, `release-assets.githubusercontent.com`). Every URL, including each redirect, is checked against this allowlist, and only HTTPS is allowed.
- sends nothing about you or your PC. The request carries only a `User-Agent: DeskPods/<version>` header.
- never installs anything on its own. When a newer release is found, it shows a notification and asks first (**Install & Restart** / **Later**). An update downloads the release ZIP, checks GitHub's SHA-256 digest when GitHub provides one, checks that the new `DeskPods.exe` is a real DeskPods build, keeps the old file as `DeskPods.exe.bak`, and restores it if the copy fails. If the DeskPods folder is read-only, it opens the GitHub release page instead.

With automatic updates off and no click on **Check for updates**, DeskPods makes zero network calls. You can confirm this with a firewall or a network monitor. The `--selftest` also checks that the updater made no network calls.

## Why DeskPods uses low-level mouse and keyboard hooks

Windows has no API for "select several desktop icons with a rubber band that spans two monitors" or "right-click the empty desktop". To support this, DeskPods installs two low-level hooks (see [`src/DeskMouse.cs`](src/DeskMouse.cs)):

- **Mouse hook (`WH_MOUSE_LL`)** – sees mouse button presses so open menus close when you click outside them. While Desktop / Host Mode is on, it also notices a right-click on the bare desktop (to show the DeskPods desktop menu instead of Explorer's) and follows a left-button drag that starts on the bare desktop (to draw the rubber-band selection). Every other mouse event is passed on untouched.
- **Keyboard hook (`WH_KEYBOARD_LL`)** – reacts **only** to `Esc` and `Delete`, and only while desktop icons are selected **and** the desktop itself is the focused window. `Esc` clears the selection, `Delete` moves the selection to the Recycle Bin (never a permanent delete). Every other key is passed on untouched.

What the hooks do **not** do: they do not log, record or store keystrokes or mouse activity, they never inject input, and nothing is sent anywhere.

DeskPods runs as a normal user (`asInvoker`, no administrator rights). It only changes a few reversible per-user Windows settings (hiding the normal desktop icons while it draws its own, optional single-click opening, optional start with Windows), and all of them can be undone – see *Clean uninstall & emergency restore* in the [README](README.md).

## Unsigned beta and Windows SmartScreen

DeskPods is an unsigned open-source beta. Windows SmartScreen shows *"Windows protected your PC"* for any `.exe` that is not signed with a paid code-signing certificate and does not yet have download reputation. This warning does not mean the file is harmful, but you should only run it if you trust the source.

To be sure of what you run, you can:

- **Build it yourself** from source with `build.ps1` (only the C# compiler that ships with Windows is needed) and compare it with the release.
- **Check the GitHub Actions build**: every push to `main` is built and self-tested on GitHub's own Windows runners directly from the public source ([Build & Test workflow](https://github.com/MatanBoo/DeskPods/actions/workflows/build.yml)). The built `DeskPods.exe` is available there as a downloadable artifact.
- **Scan the download** on [VirusTotal](https://www.virustotal.com).

## Reporting a vulnerability

Please **do not** open a public issue for a security vulnerability.

Instead, report it privately through GitHub: open the [Security tab](https://github.com/MatanBoo/DeskPods/security) and choose **Report a vulnerability** (private vulnerability reporting), if it is available.

If private reporting is not available, please open a public [issue](https://github.com/MatanBoo/DeskPods/issues) that only asks for a private contact channel, without any details of the vulnerability.

For normal, non-sensitive bugs, please open a regular [issue](https://github.com/MatanBoo/DeskPods/issues).

Please include the DeskPods version, your Windows version, and steps to reproduce. Thank you for helping keep DeskPods safe.
