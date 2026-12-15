# DeskPods community widgets

This repository is the catalog of **community widgets** for [DeskPods](https://github.com/MatanBoo/DeskPods).
DeskPods reads `index.json` from here and lists the widgets in its store under **Community**.

> Community widgets are **not official and not checked by the DeskPods developer**. Users see a warning before they enter the Community section and install widgets at their own risk.

## Why community widgets are safe by design

A community widget is **one JSON file** (`widget.json`) that only *describes* what to show. It contains **no code**:

- Nothing is executed. There is no HTML, no JavaScript and no scripting of any kind. Text from a package or from the internet is always shown as plain text.
- No file or system access. A package can't read, write or open files, apps or links.
- Network access only to the hosts listed in `network` (at most 5): **HTTPS GET only**, standard port, no redirects, public addresses only (no localhost or home-network addresses), 10 s timeout, answers up to 256 KB (images up to 1 MB), each data source refreshed at most every 5 minutes.
- Size limits: the package is at most 64 KB, with at most 40 layout elements and 3 data sources.

DeskPods checks every rule again before it installs a widget and every time it loads one.

## Submit a widget

1. Fork this repository.
2. Create `widgets/<your-id>/widget.json`. The folder name must equal the widget `id`, for example `yourname.weather-mini`. You may add a `README.md`, a logo and screenshots / videos next to it (png, jpg, gif, webp up to 2 MB; mp4, webm up to 25 MB). No other files are allowed.
3. Run `node tools/validate.mjs --write-index` (Node 18 or newer, no install needed). It checks your widget and updates `index.json`.
4. Open a pull request. The **Validate widgets** GitHub Action checks it automatically. A pull request may only change `widgets/<id>/` and `index.json`.
5. To update your widget, bump `version` and repeat.

## widget.json format (format 1, type "declarative")

```json
{
  "format": 1,
  "type": "declarative",
  "id": "yourname.crypto-mini",
  "name": { "en": "Crypto mini", "he": "קריפטו קטן" },
  "description": { "en": "Bitcoin price." },
  "author": "yourname",
  "author_github": "yourname",
  "version": "1.0.0",
  "published": "2026-12-15",
  "updated": "2026-12-15",
  "logo": "logo.png",
  "media": [{ "type": "image", "url": "screenshot.png", "caption": "On the desktop" }],
  "width": 220,
  "network": ["api.coingecko.com"],
  "data": { "price": { "url": "https://api.coingecko.com/api/v3/simple/price?ids=bitcoin&vs_currencies=usd", "refresh": 600 } },
  "sample": { "price": { "bitcoin": { "usd": 100000 } } },
  "layout": [
    { "type": "title", "text": "Bitcoin" },
    { "type": "big", "text": "${price.bitcoin.usd|int}" }
  ]
}
```

- `name` / `description`: a text, or texts per language code (`en` is required; also `he`, `ru`, `ar`, `es`, `fr`, `de`, `pt`, `zh`).
- `author_github`: your GitHub user name. The store shows your avatar (`https://github.com/<user>.png`) and opens your GitHub profile when someone clicks your name.
- `published` / `updated`: dates like `2026-12-15`.
- `repo` (optional): the widget's GitHub repository as `owner/name`. The store can sort widgets by its GitHub stars; widgets without a repo are listed last in that order.

### Store badges

Next to a widget's name the store can show: a star (recommended by the developer), a check mark (created by the developer) and a shield (verified and checked). These come only from `curation.json`, which only the maintainer edits; a widget submission can't set them.

- `logo`: an image next to `widget.json` (or on GitHub), shown on the widget's store page.
- `media`: up to 8 screenshots / videos: `{ "type": "image" | "video", "url": "shot.png", "poster": "poster.png", "caption": "..." }`. Files sit next to `widget.json` or on GitHub (`raw.githubusercontent.com`, `user-images.githubusercontent.com`). Images open enlarged; videos open in the viewer's player or browser. DeskPods downloads media only from this catalog or GitHub, checks the size and that images are real images, and caches them locally.
- `sample`: example data used for the store preview and until the first real answer arrives.
- Placeholders: `{source.path.to[0].field}`, with an optional format `|int`, `|n0`…`|n4`, `|pct`, `|upper`, `|lower`. Inside a `list`, paths are relative to each item.

| type | fields |
|---|---|
| `title`, `text`, `caption`, `big` | `text` |
| `divider` | none |
| `spacer` | `height` (up to 40) |
| `bar` | `label`, `value`, `max` (default 100) |
| `list` | `items` (a placeholder that points at a list), `text`, `sub`, `limit` (1-10) |
| `image` | `url` (a fixed https address on a declared host), `height` (up to 200) |
| `clock` | `label`, `tz` (a Windows time zone id, for example `Tokyo Standard Time`), `format` (for example `HH:mm`) |
| `countdown` | `label`, `to` (for example `2027-01-01T00:00:00`) |

The JSON Schemas are in `schema/`.

---

### בעברית, בקצרה

ווידג'ט קהילה הוא קובץ JSON אחד שרק מתאר מה להציג. אין בו קוד, ואין לו גישה לקבצים או למחשב. הוא יכול להתחבר רק לכתובות HTTPS שהוא מצהיר עליהן. כדי להגיש ווידג'ט: פותחים pull request עם `widgets/<id>/widget.json`, והבדיקה האוטומטית מאשרת אותו.

## Translations (all 9 DeskPods languages)

Every text a user reads can be translated. Languages: he, en, ru, ar, es, fr, de, pt, zh. English is the fallback, so a widget with only English still works.

- name / description: an object, e.g. "name": { "en": "World clocks", "he": "שעונים בעולם", "es": "Relojes mundiales" }
- layout text / sub / label: keep the English text and add "text_i18n" (or "sub_i18n" / "label_i18n"), e.g.
  { "type": "text", "text": "Forks: {repo.forks_count|int}", "text_i18n": { "he": "פורקים: {repo.forks_count|int}" } }
  A translation must use exactly the same {placeholders} as the English text.
- media: "caption_i18n" next to "caption".

Numbers ({x|int}, {x|n2}, {x|pct}) and clocks follow the language the user picked in DeskPods. Older DeskPods versions ignore the *_i18n fields and show English.
