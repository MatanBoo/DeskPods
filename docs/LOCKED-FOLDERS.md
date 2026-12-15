# Locked folders (v0.11, local branch feature/locked-folder)

A locked folder is a DeskPods folder whose contents are encrypted on this PC and appear only after the password (or Windows Hello) is given.

## Crypto
- AES-256-GCM (Windows CNG, bcrypt.dll). Every chunk / record is authenticated: any change, truncation or swap is refused.
- Password -> PBKDF2-HMAC-SHA256, 600,000 iterations, random 16-byte salt -> key that wraps a random 32-byte master key (AAD "DeskPods/pw/v1|id").
- Item list (names, icons, paths): one sealed blob `index.dpv` (AAD "DeskPods/index/v1|id"). The folder json in `folders\` never contains items.
- Files: `files\<entry>.dpv` = "DPVF", v1, 8-byte nonce prefix, then 1 MiB chunks [len][cipher][tag]; nonce = prefix + counter; AAD binds folder, file, chunk number and "last chunk".
- Windows Hello (optional): the master key is also wrapped with the user's default Hello decryption key (Microsoft Passport KSP). Turning it on needs no prompt; unlocking shows the Hello prompt. The password always works.
- Changing the password re-wraps only the master key (files are not re-encrypted).

## Storage
`%LOCALAPPDATA%\DeskPods\vaults\<folder id>\{vault.json, index.dpv, files\*.dpv}`.
Opened files are decrypted to `%TEMP%\DeskPods_vault\<folder>\<entry>\`, kept at least 60 s and while a program holds them, synced back if changed, then deleted. Crash leftovers are synced at the next unlock.

## Behaviour
- Created from the desktop right-click menu or the DeskPods window ("New locked folder"); warning first (9 languages, "Don't show again").
- Dropped files: encrypted + verified on a background thread (progress in the folder), added on the UI thread, original deleted only if unchanged since.
- Programs (.exe etc.) and files under Windows / Program Files stay in place (only hidden in the list). Folders are refused.
- Locks when the folder closes, after 5 min idle, on Windows lock, and on exit.
- Settings: lock now, change password, Windows Hello on/off, remove lock (decrypts everything into a normal desktop folder, vault deleted only if all succeeded). A locked folder with files can't be deleted until the lock is removed.

## Limits
- Open temp copies are plain while open; deleting originals is a normal delete (not a secure wipe).
- Editors that don't keep the file open may lose edits made after the copy was cleaned.
- Forgotten password = data gone (by design). Uninstalling an MSIX build removes its virtualized vault folder.

## Tests
`DeskPods.exe --locktest <dir>` (39 checks; also part of `--selftest`).
