//! Updates. Asks GitHub for the newest version, and installs it over this one if it is really ours.

use minisign_verify::{PublicKey, Signature};
use std::os::windows::process::CommandExt;
use std::path::PathBuf;
use std::process::Command;
use windows_sys::Win32::System::Threading::CREATE_NO_WINDOW;

pub const VERSION: &str = env!("CARGO_PKG_VERSION");
const RELEASES: &str = "https://github.com/fr4gout/glide/releases";
/// Only installers signed with the matching private key are ever run. See installer/sign.mjs.
const KEY: &str = include_str!("../installer/glide.pub");

pub struct News {
    pub version: String,
    signature: Signature,
}

fn numbers(version: &str) -> Option<[u32; 3]> {
    let parts: Option<Vec<u32>> = version.split('.').map(|p| p.parse().ok()).collect();
    parts?.try_into().ok()
}

fn setup(version: &str) -> String {
    format!("Glide_{version}_setup.exe")
}

/// latest.txt is the version on the first line and the installer's signature below it.
fn read(text: &str) -> Option<News> {
    let (version, signature) = text.split_once('\n')?;
    let [a, b, c] = numbers(version.trim())?;
    ([a, b, c] > numbers(VERSION)?).then_some(News { version: format!("{a}.{b}.{c}"), signature: Signature::decode(signature).ok()? })
}

/// The signed comment names the file, so an old installer cannot pass as a new one.
fn genuine(installer: &[u8], news: &News) -> bool {
    let key = PublicKey::from_base64(KEY.trim());
    key.is_ok_and(|k| k.verify(installer, &news.signature, false).is_ok()) && news.signature.trusted_comment() == setup(&news.version)
}

/// Windows 10 and 11 come with curl, so Glide needs no download code of its own.
fn fetch(url: &str, seconds: &str) -> Option<Vec<u8>> {
    let curl = PathBuf::from(std::env::var_os("SystemRoot")?).join("System32").join("curl.exe");
    let safe = ["-q", "-fsSL", "--proto", "=https", "--proto-redir", "=https", "--max-filesize", "100000000", "--max-time", seconds, url];
    let out = Command::new(curl).args(safe).creation_flags(CREATE_NO_WINDOW).output().ok()?;
    out.status.success().then_some(out.stdout)
}

/// A newer version, if there is one.
pub fn check() -> Option<News> {
    read(&String::from_utf8(fetch(&format!("{RELEASES}/latest/download/latest.txt"), "20")?).ok()?)
}

/// Downloads, checks and starts the installer. It closes Glide, replaces it and starts it again; settings stay.
pub fn install() -> Option<()> {
    let news = check()?;
    let name = setup(&news.version);
    let installer = fetch(&format!("{RELEASES}/download/v{}/{name}", news.version), "600")?;
    if !genuine(&installer, &news) {
        return None;
    }
    let folder = PathBuf::from(std::env::var_os("LOCALAPPDATA")?).join("Glide").join("update");
    _ = std::fs::remove_dir_all(&folder); // the previous update
    std::fs::create_dir_all(&folder).ok()?;
    let file = folder.join(name);
    std::fs::write(&file, installer).ok()?;
    Command::new(file).args(["/S", "/UPDATE"]).spawn().ok().map(drop)
}

#[cfg(test)]
mod tests {
    use super::*;

    /// "hello" signed as version 9.8.7 with the real key.
    const LATEST: &str = include_str!("../installer/test-latest.txt");

    #[test]
    fn only_signed_and_newer_versions_are_accepted() {
        let news = read(LATEST).unwrap();
        assert_eq!(news.version, "9.8.7");
        assert!(genuine(b"hello", &news));
        assert!(!genuine(b"hellp", &news), "a changed installer");
        let renamed = read(&LATEST.replacen("9.8.7", "9.9.9", 1)).unwrap();
        assert!(!genuine(b"hello", &renamed), "an old installer under a new number");
        let same = LATEST.replacen("9.8.7", VERSION, 1);
        for bad in [same.as_str(), "", "9.8.7", "9.8\nx", "<!doctype html>\n<html>", "9.8.7.6\nx"] {
            assert!(read(bad).is_none(), "{bad}");
        }
        assert!(numbers("1.10.0") > numbers("1.9.9"));
    }
}
