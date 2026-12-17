# Security Policy

## Supported versions

| Version | Supported |
| --- | --- |
| `v0.9.x-beta` (latest beta) | :white_check_mark: |
| Older builds | :x: |

DeskPods is a young beta. Security fixes are released as a new beta on the [Releases](https://github.com/MatanBoo/DeskPods/releases) page.

## Offline by default – zero telemetry, no accounts

DeskPods has no telemetry, no analytics, no ads and no account, and it does not run a backend. A fresh install does not connect to the internet. Every optional online feature, and the exact request each one makes, is listed in the [Privacy Policy](PRIVACY.md). The signing policy's [privacy section](CODE_SIGNING_POLICY.md#privacy-policy) points to the same page.

The update check in [`src/Updater.cs`](src/Updater.cs) runs only when you:

- click **Check for updates** in *Settings*,
- open **Choose a version**, or
- turn on **Automatic updates** (off by default; the first-run welcome screen asks). Then DeskPods checks at most once every 12 hours.

When it does run, DeskPods:

- contacts **only** `https://api.github.com/repos/MatanBoo/DeskPods/releases` and the GitHub release download hosts (`github.com/MatanBoo/DeskPods/`, `objects.githubusercontent.com`, `release-assets.githubusercontent.com`). Every URL, including each redirect, is checked against this allowlist, and only HTTPS is allowed.
- sends no account or device profile. The request carries a `User-Agent: DeskPods/<version>` header.
- never installs anything on its own. When a newer release is found, it shows a notification and asks first (**Install & Restart** / **Later**). An update downloads the release ZIP, checks GitHub's SHA-256 digest when GitHub provides one, checks that the new `DeskPods.exe` is a real DeskPods build, keeps the old file as `DeskPods.exe.bak`, and restores it if the copy fails. If the DeskPods folder is read-only, it opens the GitHub release page instead.

Other network code (optional widgets, the Widget Store, and *Download missing game pictures* in [`src/GamesUi.cs`](src/GamesUi.cs)) runs only after you turn that feature on or open that page. With those off, and with automatic updates off, DeskPods makes no network calls. You can confirm this with a firewall or a network monitor. The `--selftest` also checks that the updater made no network calls during the test.

## Why DeskPods uses low-level mouse and keyboard hooks

Windows has no API for "select several desktop icons with a rubber band that spans two monitors" or "right-click the empty desktop". To support this, DeskPods installs two low-level hooks (see [`src/DeskMouse.cs`](src/DeskMouse.cs)):

- **Mouse hook (`WH_MOUSE_LL`)** – sees mouse button presses so open menus close when you click outside them. While Desktop / Host Mode is on, it also notices a right-click on the bare desktop (to show the DeskPods desktop menu instead of Explorer's) and follows a left-button drag that starts on the bare desktop (to draw the rubber-band selection). Every other mouse event is passed on untouched.
- **Keyboard hook (`WH_KEYBOARD_LL`)** – reacts **only** to `Esc` and `Delete`, and only while desktop icons are selected **and** the desktop itself is the focused window. `Esc` clears the selection, `Delete` moves the selection to the Recycle Bin (never a permanent delete). Every other key is passed on untouched.

What the hooks do **not** do: they do not log, record or store keystrokes or mouse activity, they never inject input, and nothing is sent anywhere.

DeskPods runs as a normal user (`asInvoker`, no administrator rights). It only changes a few reversible per-user Windows settings (hiding the normal desktop icons while it draws its own, optional single-click opening, optional start with Windows), and all of them can be undone – see *Clean uninstall & emergency restore* in the [README](README.md).

## Code signing, SmartScreen and antivirus false positives

The current DeskPods beta builds are not code-signed yet. DeskPods has applied for free open-source code signing through [SignPath Foundation](https://signpath.org/), and the application is pending. Once it is approved, every release of `DeskPods.exe` and `DeskPods-Setup.exe` will be signed by GitHub Actions straight from this public repository, with manual approval for each release. See the [Code signing policy](CODE_SIGNING_POLICY.md) for the team roles and the build process, and the [Privacy Policy](PRIVACY.md) for every network call.

Until then, Windows SmartScreen shows *"Windows protected your PC"*, because it flags any `.exe` that has no code-signing certificate and not much download reputation. A few antivirus engines on [VirusTotal](https://www.virustotal.com) may also flag the files with generic, heuristic detections. These are false positives: a small, new, unsigned program that uses low-level mouse and keyboard hooks (explained above) matches some heuristics, even though the hooks never record or send anything. Still, only run a file if you trust its source.

To be sure of what you run, you can:

- **Compare the SHA-256 checksum**: every release and every GitHub Actions build includes `SHA256SUMS.txt`. In PowerShell, run `Get-FileHash .\DeskPods-Setup.exe -Algorithm SHA256` and compare the result with the matching line (on Linux, macOS or Git Bash: `sha256sum -c SHA256SUMS.txt`).
- **Verify the build provenance**: with the [GitHub CLI](https://cli.github.com/), run `gh attestation verify DeskPods-Setup.exe --repo MatanBoo/DeskPods` to see the workflow run and commit that built the file.
- **Check the GitHub Actions build**: every push to `main` is built and self-tested on GitHub's own Windows runners directly from the public source ([Build & Test workflow](https://github.com/MatanBoo/DeskPods/actions/workflows/build.yml)). `DeskPods.exe`, `DeskPods-Setup.exe`, the portable ZIP and `SHA256SUMS.txt` are available there as a downloadable artifact.
- **Build it yourself** from source with `build.ps1` (only the C# compiler that ships with Windows is needed) and read every line that goes into it. Your build will work the same, but it will not be byte-for-byte identical, because that compiler stamps a build time and a unique ID into every `.exe`.

If an antivirus product flags DeskPods, please report it to that vendor as a false positive, and feel free to open an [issue](https://github.com/MatanBoo/DeskPods/issues) with the detection name.

## Reporting a vulnerability

Please **do not** open a public issue for a security vulnerability.

Instead, report it privately through GitHub: open the [Security tab](https://github.com/MatanBoo/DeskPods/security) and choose **Report a vulnerability** (private vulnerability reporting), if it is available.

If private reporting is not available, please open a public [issue](https://github.com/MatanBoo/DeskPods/issues) that only asks for a private contact channel, without any details of the vulnerability.

For normal, non-sensitive bugs, please open a regular [issue](https://github.com/MatanBoo/DeskPods/issues).

Please include the DeskPods version, your Windows version, and steps to reproduce. Thank you for helping keep DeskPods safe.
