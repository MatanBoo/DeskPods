#!/usr/bin/env node
// DeskPods community widget validator (no dependencies). Runs in the GitHub Action on every pull request,
// and locally:  node tools/validate.mjs            -> checks every widget + index.json
//               node tools/validate.mjs --write-index -> rebuilds index.json from the widgets folder
// The rules match the ones DeskPods itself applies before it installs or runs a community widget (src/WidgetCommunity.cs).
import { readFileSync, writeFileSync, readdirSync, statSync, existsSync } from "node:fs";
import { createHash } from "node:crypto";
import { join } from "node:path";

const ROOT = new URL("..", import.meta.url).pathname.replace(/^\/([A-Za-z]:)/, "$1");
const MAX_BYTES = 65536, MAX_ELEMENTS = 40, MAX_SOURCES = 3, MAX_HOSTS = 5, MAX_TEXT = 300;
const TYPES = ["title", "text", "caption", "big", "divider", "spacer", "bar", "list", "image", "clock", "countdown"];
const FIELDS = ["text", "sub", "label", "items", "value", "max", "url", "format", "tz", "to", "limit", "height", "type", "text_i18n", "sub_i18n", "label_i18n"];
// the 9 DeskPods languages. Any text a user reads can be translated: name / description as { "en": ..., "he": ... },
// layout text / sub / label with "text_i18n": { "he": ..., "es": ... }, media "caption_i18n". English (or the plain text) is the fallback.
export const LANGS = ["he", "en", "ru", "ar", "es", "fr", "de", "pt", "zh"];
const PH = s => [...String(s || "").matchAll(/\{[^{}]*\}/g)].map(m => m[0]).sort().join("|");
function i18n(v, plain, max, what, err) {
  if (!v || typeof v !== "object" || Array.isArray(v)) { err.push(what + " must be an object of language: text"); return; }
  for (const [k, t] of Object.entries(v)) {
    if (!LANGS.includes(k)) err.push(what + ": unknown language " + k);
    else if (typeof t !== "string" || !t.trim() || t.length > max) err.push(what + "." + k + " must be a short text");
    else if (plain && PH(t) !== PH(plain)) err.push(what + "." + k + " must use the same {placeholders} as the English text");
  }
}
const ID_RX = /^[a-z0-9][a-z0-9-]{1,40}(\.[a-z0-9][a-z0-9-]{0,40}){0,4}$/;
const HOST_RX = /^(?=.{4,253}$)([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,24}$/;
const REPO_RX = /^[A-Za-z0-9](?:[A-Za-z0-9]|-(?=[A-Za-z0-9])){0,38}\/[A-Za-z0-9._-]{1,100}$/;
const USER_RX = /^[A-Za-z0-9](?:[A-Za-z0-9]|-(?=[A-Za-z0-9])){0,38}$/, DATE_RX = /^\d{4}-\d{2}-\d{2}$/;
const MEDIA_REL_RX = /^[A-Za-z0-9_\-]+(\/[A-Za-z0-9_\-]+){0,2}\.(png|jpg|jpeg|gif|webp|mp4|webm)$/i;
const GITHUB_HOSTS = ["github.com", "raw.githubusercontent.com", "avatars.githubusercontent.com", "user-images.githubusercontent.com"];
const MAX_IMAGE = 2 * 1048576, MAX_VIDEO = 25 * 1048576, MAX_MEDIA = 8;
const isVideo = u => /\.(mp4|webm)(\?.*)?$/i.test(u || "");
// a logo / screenshot / video: a file next to widget.json, or https on GitHub
function mediaRefOk(u, video) {
  if (typeof u !== "string" || !u || u.length > 300 || u.includes("..")) return false;
  if (/^https:\/\//i.test(u)) { try { const x = new URL(u); return !x.port && !x.username && GITHUB_HOSTS.includes(x.hostname.toLowerCase()) && isVideo(u) === video; } catch { return false; } }
  return MEDIA_REL_RX.test(u) && isVideo(u) === video;
}
const VER_RX = /^\d{1,4}\.\d{1,4}\.\d{1,4}$/, SRC_RX = /^[a-z][a-z0-9_]{0,19}$/, FMT_RX = /^[Hhmsdyt:./ \-]{1,20}$/;

const hostOk = h => typeof h === "string" && HOST_RX.test(h) && h !== "localhost" && !/\.(local|localhost|internal|lan)$/.test(h);
function urlOk(u, hosts) {
  try {
    const x = new URL(u);
    if (u.length > 400) return "address is too long";
    if (x.protocol !== "https:") return "only https addresses are allowed";
    if (x.port || x.username || x.password) return "no custom ports or user names";
    if (!hosts.includes(x.hostname.toLowerCase())) return "host " + x.hostname + " is not declared in network";
    return "";
  } catch { return "not a valid address"; }
}
function texts(v, max, what, err) {
  const o = typeof v === "string" ? { en: v } : (v && typeof v === "object" && !Array.isArray(v) ? v : {});
  const vals = Object.entries(o).filter(([k, s]) => typeof s === "string" && k.length <= 5).map(([, s]) => s);
  if (!vals.length || vals.some(s => !s.trim())) err.push(what + " is missing");
  if (vals.some(s => s.length > max)) err.push(what + " is longer than " + max);
  if (!("en" in o)) err.push(what + " needs an English (en) text");
  for (const k of Object.keys(o)) if (!LANGS.includes(k)) err.push(what + ": unknown language " + k);
  return o;
}
export function validate(raw) {
  const err = [];
  if (Buffer.byteLength(raw, "utf8") > MAX_BYTES) return { err: ["the package is bigger than 64 KB"] };
  let o; try { o = JSON.parse(raw); } catch (e) { return { err: ["not valid JSON: " + e.message] }; }
  if (!o || typeof o !== "object" || Array.isArray(o)) return { err: ["not a JSON object"] };
  if (o.format !== 1) err.push("format must be 1");
  if (o.type !== "declarative") err.push(o.type === "web" ? "HTML/JS widgets are not supported yet" : 'type must be "declarative"');
  if (typeof o.id !== "string" || o.id.length > 64 || !ID_RX.test(o.id)) err.push("id must look like author.widget-name (a-z, 0-9, -, .)");
  texts(o.name, 40, "name", err); texts(o.description, MAX_TEXT, "description", err);
  if (typeof o.author !== "string" || !o.author.trim() || o.author.length > 40) err.push("author is missing or longer than 40");
  if (typeof o.version !== "string" || !VER_RX.test(o.version)) err.push("version must be like 1.0.0");
  if ("width" in o && !(Number.isInteger(o.width) && o.width >= 140 && o.width <= 480)) err.push("width must be 140-480");
  const hosts = [];
  if ("network" in o) {
    if (!Array.isArray(o.network)) err.push("network must be a list of host names");
    else for (const h of o.network) { if (!hostOk(h)) err.push("network host not allowed: " + h); else if (!hosts.includes(h)) hosts.push(h); }
    if (hosts.length > MAX_HOSTS) err.push("at most " + MAX_HOSTS + " network hosts");
  }
  if ("data" in o) {
    if (!o.data || typeof o.data !== "object" || Array.isArray(o.data)) err.push("data must be an object");
    else {
      const keys = Object.keys(o.data); if (keys.length > MAX_SOURCES) err.push("at most " + MAX_SOURCES + " data sources");
      for (const k of keys) {
        const s = o.data[k]; if (!SRC_RX.test(k) || !s || typeof s !== "object") { err.push("bad data source " + k); continue; }
        const why = urlOk(s.url || "", hosts); if (why) err.push("data " + k + ": " + why);
        if ("refresh" in s && !(Number.isInteger(s.refresh) && s.refresh >= 300)) err.push("data " + k + ": refresh must be 300 seconds or more");
      }
    }
  }
  if ("repo" in o && !(typeof o.repo === "string" && REPO_RX.test(o.repo) && !/\/\.\.?$/.test(o.repo))) err.push("repo must be a GitHub repository: owner/name");
  if ("author_github" in o && !(typeof o.author_github === "string" && USER_RX.test(o.author_github))) err.push("author_github must be a GitHub user name");
  for (const k of ["published", "updated"]) if (k in o && !(typeof o[k] === "string" && DATE_RX.test(o[k]) && !isNaN(Date.parse(o[k])))) err.push(k + " must be a date like 2026-12-15");
  if (o.published && o.updated && o.updated < o.published) err.push("updated is before published");
  if ("logo" in o && !mediaRefOk(o.logo, false)) err.push("logo must be an image file next to widget.json or an https address on GitHub");
  if ("media" in o) {
    if (!Array.isArray(o.media)) err.push("media must be a list");
    else {
      if (o.media.length > MAX_MEDIA) err.push("at most " + MAX_MEDIA + " screenshots / videos");
      for (const m of o.media) {
        if (!m || typeof m !== "object") { err.push("media item is not an object"); continue; }
        if (m.type !== "image" && m.type !== "video") { err.push("media type must be image or video"); continue; }
        if (!mediaRefOk(m.url, m.type === "video")) err.push("media url must be a " + (m.type === "video" ? ".mp4 / .webm" : "png / jpg / gif / webp") + " file next to widget.json or an https address on GitHub");
        if ("poster" in m && !mediaRefOk(m.poster, false)) err.push("media poster must be an image");
        if ("caption" in m && !(typeof m.caption === "string" && m.caption.length <= 120)) err.push("media caption is longer than 120");
        if ("caption_i18n" in m) i18n(m.caption_i18n, m.caption, 120, "media caption_i18n", err);
      }
    }
  }
  if ("sample" in o && (!o.sample || typeof o.sample !== "object" || Array.isArray(o.sample))) err.push("sample must be an object");
  if (!Array.isArray(o.layout) || !o.layout.length) err.push("layout is missing");
  else {
    if (o.layout.length > MAX_ELEMENTS) err.push("at most " + MAX_ELEMENTS + " layout elements");
    for (const e of o.layout) {
      if (!e || typeof e !== "object") { err.push("layout element is not an object"); continue; }
      if (!TYPES.includes(e.type)) { err.push("unknown layout type: " + e.type); continue; }
      for (const [k, v] of Object.entries(e)) {
        if (!FIELDS.includes(k)) err.push(e.type + ": unknown field " + k);
        else if (k.endsWith("_i18n")) i18n(v, e[k.slice(0, -5)], MAX_TEXT, e.type + "." + k, err);
        else if (k !== "type" && !(typeof v === "string" || typeof v === "number") || String(v).length > MAX_TEXT) err.push(e.type + "." + k + " must be a short text");
      }
      if (e.type === "image" && (String(e.url || "").includes("{") || urlOk(e.url || "", hosts))) err.push("image url must be a fixed https address on a declared host");
      if (e.type === "clock" && e.format && !FMT_RX.test(e.format)) err.push("clock format may use only H h m s d y t : . / - and spaces");
      if (e.type === "countdown" && isNaN(Date.parse(e.to || ""))) err.push("countdown.to must be a date like 2027-01-01T00:00:00");
      if (e.type === "list" && !e.items) err.push("list.items is missing");
    }
  }
  return { err, pkg: o, hosts };
}

function looksLikeImage(b) {
  if (!b || b.length < 12) return false;
  if (b[0] === 0x89 && b[1] === 0x50 && b[2] === 0x4E && b[3] === 0x47) return true;
  if (b[0] === 0xFF && b[1] === 0xD8 && b[2] === 0xFF) return true;
  if (b[0] === 0x47 && b[1] === 0x49 && b[2] === 0x46) return true;
  return b.toString("latin1", 0, 4) === "RIFF" && b.toString("latin1", 8, 12) === "WEBP";
}
const sha = b => createHash("sha256").update(b).digest("hex");
function main() {
  const write = process.argv.includes("--write-index");
  const dir = join(ROOT, "widgets"); const problems = []; const entries = [];
  const cp = join(ROOT, "curation.json"); const curation = { recommended: [], by_developer: [], verified: [] };
  if (existsSync(cp)) { try { const c = JSON.parse(readFileSync(cp, "utf8")); for (const k of Object.keys(curation)) if (Array.isArray(c[k])) curation[k] = c[k].filter(x => typeof x === "string" && ID_RX.test(x)); } catch { problems.push("curation.json is not valid JSON"); } }
  for (const id of readdirSync(dir).sort()) {
    const wdir = join(dir, id); if (!statSync(wdir).isDirectory()) { problems.push("widgets/" + id + ": only folders are allowed here"); continue; }
    const walk = (d, rel) => { for (const f of readdirSync(d)) { const full = join(d, f), r = rel ? rel + "/" + f : f; if (statSync(full).isDirectory()) { if (r.split("/").length > 3) problems.push("widgets/" + id + "/" + r + ": folders too deep"); else walk(full, r); } else if (!(r === "widget.json" || r === "README.md" || MEDIA_REL_RX.test(r))) problems.push("widgets/" + id + "/" + r + ": only widget.json, README.md and image / video files are allowed"); else if (MEDIA_REL_RX.test(r)) { const size = statSync(full).size; if (size > (isVideo(r) ? MAX_VIDEO : MAX_IMAGE)) problems.push("widgets/" + id + "/" + r + ": too big (images up to 2 MB, videos up to 25 MB)"); if (!isVideo(r) && !looksLikeImage(readFileSync(full))) problems.push("widgets/" + id + "/" + r + ": not a real image"); } } };
    walk(wdir, "");
    const file = join(wdir, "widget.json"); if (!existsSync(file)) { problems.push("widgets/" + id + ": widget.json is missing"); continue; }
    const bytes = readFileSync(file); const { err, pkg, hosts } = validate(bytes.toString("utf8"));
    for (const e of err) problems.push("widgets/" + id + "/widget.json: " + e);
    const refs = pkg ? [pkg.logo, ...(Array.isArray(pkg.media) ? pkg.media.flatMap(m => [m && m.url, m && m.poster]) : [])].filter(u => typeof u === "string" && !/^https:/i.test(u)) : [];
    for (const r of refs) if (!existsSync(join(wdir, r))) problems.push("widgets/" + id + "/" + r + ": referenced but missing");
    if (pkg && pkg.id !== id) problems.push("widgets/" + id + ": the folder name must equal the widget id (" + pkg.id + ")");
    if (!err.length && pkg) entries.push({
      id: pkg.id, name: typeof pkg.name === "string" ? pkg.name : pkg.name.en, description: typeof pkg.description === "string" ? pkg.description : pkg.description.en,
      author: pkg.author, author_github: pkg.author_github || null, avatar: pkg.author_github ? "https://github.com/" + pkg.author_github + ".png" : null,
      published: pkg.published || null, updated: pkg.updated || pkg.published || null,
      logo: pkg.logo ? (/^https:/i.test(pkg.logo) ? pkg.logo : "widgets/" + id + "/" + pkg.logo) : null,
      media: (pkg.media || []).map(m => ({ type: m.type, url: /^https:/i.test(m.url) ? m.url : "widgets/" + id + "/" + m.url, ...(m.caption ? { caption: m.caption } : {}), ...(m.caption_i18n ? { caption_i18n: m.caption_i18n } : {}) })),
      ...(typeof pkg.name === "object" && Object.keys(pkg.name).length > 1 ? { name_i18n: Object.fromEntries(Object.entries(pkg.name).filter(([k]) => k !== "en")) } : {}),
      ...(typeof pkg.description === "object" && Object.keys(pkg.description).length > 1 ? { description_i18n: Object.fromEntries(Object.entries(pkg.description).filter(([k]) => k !== "en")) } : {}),
      version: pkg.version, package: "widgets/" + id + "/widget.json", sha256: sha(bytes), bytes: bytes.length, network: hosts,
      repo: pkg.repo || null,
      // badges come only from curation.json, which only the maintainer can change (a submission may touch only widgets/<id>/ and index.json)
      recommended: curation.recommended.includes(pkg.id), by_developer: curation.by_developer.includes(pkg.id), verified: curation.verified.includes(pkg.id)
    });
  }
  const index = { format: 1, name: "DeskPods community widgets", widgets: entries };
  const want = JSON.stringify(index, null, 2) + "\n";
  const ip = join(ROOT, "index.json");
  if (write) writeFileSync(ip, want);
  else if (!existsSync(ip) || readFileSync(ip, "utf8").replace(/\r\n/g, "\n") !== want) problems.push("index.json is out of date: run  node tools/validate.mjs --write-index  and commit it");
  if (problems.length) { console.error(problems.map(p => "✗ " + p).join("\n")); process.exit(1); }
  console.log("✓ " + entries.length + " widgets are valid" + (write ? " (index.json written)" : ""));
}
if (process.argv[1] && import.meta.url.endsWith(process.argv[1].replace(/\\/g, "/").split("/").pop())) main();
