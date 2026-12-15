# Code signing policy

DeskPods is free, open-source software (GPL-3.0) that adds modern frosted glass folders for Windows 11. Your desktop, finally clean. This page describes how the Windows release binaries of DeskPods are built and signed.

Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

> **Status: application pending.** DeskPods has applied for free open-source code signing through SignPath Foundation, and the application is pending approval. Until it is approved, release binaries are **unsigned**, so Windows SmartScreen and some antivirus engines may warn about them (see [Verifying a download](#verifying-a-download)). Once signing is active, every release binary is signed under the policy below, and this note will be removed.

## What is signed

Only files that are built from the source code in this repository ([MatanBoo/DeskPods](https://github.com/MatanBoo/DeskPods)) are signed:

| File | What it is |
| --- | --- |
| `DeskPods.exe` | The DeskPods app (also inside the portable `DeskPods-v<version>.zip`) |
| `DeskPods-Setup.exe` | The one-file, per-user installer, which contains the signed `DeskPods.exe` |

DeskPods contains no third-party binaries. It is built with the C# compiler that ships with Windows and only uses the .NET Framework 4.8 system libraries that are part of Windows.

## How release binaries are built

All release binaries are built exclusively by GitHub Actions on GitHub-hosted `windows-latest` runners, from this public repository, by the [Build & Test workflow](.github/workflows/build.yml). No locally built binary is ever signed.

For every build, the workflow:

1. builds `DeskPods.exe` from [`src/`](src) with [`build.ps1`](build.ps1);
2. runs the built-in `--selftest` suite, and fails the build if any check fails (0 FAIL required);
3. builds `DeskPods-Setup.exe` with [`installer/DeskPodsSetup/build-installer.ps1`](installer/DeskPodsSetup/build-installer.ps1), and tests silent install, repair and uninstall;
4. packages the release files with [`package.ps1`](package.ps1), writes `SHA256SUMS.txt`, and uploads everything as a workflow artifact;
5. records a [GitHub build provenance attestation](https://docs.github.com/actions/security-for-github-actions/using-artifact-attestations) for the binaries, on pushes and releases (not on pull requests).

For a release, a tag `v<version>` that matches the version in the source starts the signing job: `DeskPods.exe` is sent to SignPath for signing, the installer is built around the **signed** `DeskPods.exe`, and then the installer is signed too. SignPath checks that each signing request comes from this repository's GitHub Actions workflow. Every signing request for a release must be approved by hand by an approver (see below).

## Team roles

| Role | Members |
| --- | --- |
| Committers and reviewers | [@MatanBoo](https://github.com/MatanBoo) (Matan Agai) |
| Approvers | [@MatanBoo](https://github.com/MatanBoo) (Matan Agai) |

- **Committers and reviewers** may change the source code. Every pull request from anyone else is reviewed by a committer before it is merged, with special attention to build scripts and workflow files.
- **Approvers** approve every signing request for a release, after checking that it was built from the expected commit of this repository.
- All team members use multi-factor authentication for GitHub and SignPath.

## Privacy policy

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

What this means for DeskPods:

- DeskPods is **100% offline by default**. It has no telemetry, no analytics and no accounts.
- The only network code is the optional update check in [`src/Updater.cs`](src/Updater.cs). It runs only when you click **Check for updates** in *Settings*, or after you turn on **Automatic updates** (off by default; the first-run welcome screen asks).
- When it runs, it only contacts GitHub Releases of this repository (`api.github.com/repos/MatanBoo/DeskPods/releases` and GitHub's release download hosts) over HTTPS. It sends nothing about you or your PC: only a `User-Agent: DeskPods/<version>` header. It never installs an update without asking first.
- The installer (`DeskPods-Setup.exe`) never connects to the internet.

GitHub's own [privacy statement](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement) applies to those update requests. More details are in [SECURITY.md](SECURITY.md#offline-by-default--zero-telemetry-no-accounts).

## Verifying a download

Anyone can check that a download is an untouched build of this repository:

- **SHA-256 checksums**: every release and every workflow run includes `SHA256SUMS.txt`. In PowerShell, run `Get-FileHash .\DeskPods-Setup.exe -Algorithm SHA256` and compare the result with the line in `SHA256SUMS.txt` (on Linux, macOS or Git Bash: `sha256sum -c SHA256SUMS.txt`).
- **Build provenance**: with the [GitHub CLI](https://cli.github.com/), run `gh attestation verify DeskPods-Setup.exe --repo MatanBoo/DeskPods`. This shows the workflow run and commit that built the file.
- **Signature** (once signing is active): right-click the file → *Properties* → *Digital Signatures*, or run `Get-AuthenticodeSignature .\DeskPods-Setup.exe`. The signer should be **SignPath Foundation**.
- **Build from source**: run `build.ps1` (see the [README](README.md#build-from-source)). The compiler that ships with Windows stamps a build time and a unique ID into every `.exe`, so your build will not be byte-for-byte identical to the release, but you can read and compare every line of code that goes into it.

## Reporting a problem

To report a security issue in DeskPods, see [SECURITY.md](SECURITY.md#reporting-a-vulnerability). If you believe a file signed with a SignPath Foundation certificate breaks this policy, you can also report it to SignPath at [support@signpath.io](mailto:support@signpath.io).
