# Privacy Policy

**Effective: December 2026. Last updated: December 17, 2026.**

This policy describes what [DeskPods](https://github.com/MatanBoo/DeskPods) does with a network connection. It matches the source in this repository. DeskPods does not operate a backend, and it does not send usage data to its author.

## Developer's privacy commitment

DeskPods is written and maintained by one independent developer, Matan Agai. Privacy is a requirement of the program, not an optional extra.

- **No telemetry.** DeskPods does not measure how you use it, and it does not phone home with crash reports, hardware details, or a unique device id.
- **No analytics and no ads.** There is no analytics SDK, no advertising SDK, and no ad network.
- **No account.** DeskPods never asks you to sign up, sign in, or create a DeskPods account.
- **No DeskPods servers.** There is no DeskPods cloud. Settings, folders, and locked-folder vaults stay on your Windows PC.
- **Offline first.** A fresh install does not connect to the internet. A connection happens only when you use a feature that needs one, and you can turn that feature off.
- **Open source.** DeskPods is [GPL-3.0](LICENSE). Every address the program can contact is in [`src/`](src). You can read those calls, and you can build `DeskPods.exe` yourself with `build.ps1` and compare it with the release.

If a sentence in this page and the code disagree, the code is what the program does. Please open an [issue](https://github.com/MatanBoo/DeskPods/issues) so the page can be corrected.

## Summary

| | |
| --- | --- |
| Data DeskPods collects for itself | None. No account, no telemetry, no analytics. |
| Where settings live | On this PC, next to `DeskPods.exe` or in `%LOCALAPPDATA%\DeskPods`. |
| Default network use | None. The clock and calendar, which are on after a fresh install, work offline. |
| Who receives a request | The third-party service named below, directly from your PC. DeskPods does not proxy, store, or forward it. |
| Installer | `DeskPods-Setup.exe` does not connect to the internet. |

## Modules, Verify, and Repair

Each DeskPods feature is a module file next to the app (`modules\DeskPods.*.dll`). A module runs only when that file is present and you left it on. Turning a module off or deleting it never deletes your own files or folders on the desktop. Turning the folders module off restores the normal Windows desktop icons.

On a GitHub / portable / Setup build, **Install from GitHub** downloads that module from this repository's GitHub Releases and checks its SHA-256 against `SHA256SUMS.txt` of the installed version. A Microsoft Store build does not download modules from GitHub.

**Verify** in Settings → About checks `DeskPods.exe`, the module files, and every installed community widget. When GitHub can be reached, the app files are compared with the published `SHA256SUMS.txt` of that version. Community widgets are compared with the SHA-256 recorded when they were installed. If GitHub cannot be reached, or this is a Store build, Verify still checks what it can on this PC and says what it checked. **Repair** runs only when you press it. It backs up the current files, then restores the official ones. It does not change your personal files, folders, or settings.

Those GitHub requests use the same hosts and headers as software updates.

## Software updates

### Direct download and GitHub builds

Update checks talk only to GitHub Releases of this repository, and only when you ask:

- **Check for updates** in *Settings*.
- **Choose a version** (the Version Picker) in *Settings*. This lists published releases so you can install another official build, including an older one.
- **Automatic updates**, which is off unless you turn it on (the first-run welcome screen asks). When it is on, DeskPods checks at most once every 12 hours. It never installs an update without asking first.

Those requests use HTTPS and are limited to:

- `https://api.github.com/repos/MatanBoo/DeskPods/releases`
- `https://github.com/MatanBoo/DeskPods/…`
- GitHub's release-download hosts `objects.githubusercontent.com` and `release-assets.githubusercontent.com`

Each redirect is checked against that list. The request sends a `User-Agent: DeskPods/<version>` header and GitHub's API version header. It does not send your name, your file list, or a description of your PC. If the DeskPods folder cannot be updated in place, DeskPods opens the release page in your browser instead of writing the file.

The code is in [`src/Updater.cs`](src/Updater.cs) and [`src/VersionPicker.cs`](src/VersionPicker.cs).

### Microsoft Store (MSIX) builds

A Store build is detected with Windows' package API (`GetCurrentPackageFullName` in [`src/WidgetCommunity.cs`](src/WidgetCommunity.cs)). In that build:

- **Choose a version is hidden.** Store updates are delivered by the Microsoft Store, not by installing a GitHub ZIP over the Store package.
- **There is no widget store.** The app does not download a widget catalog, does not ask GitHub for a star count, and does not run a community submission.
- **Three widgets are installed with the app.** Crypto + trending, World clocks, and GitHub repo stats are built into `DeskPods.exe` from the packages Matan published. They are listed on the Widgets page with the built-in widgets, and they stay off the desktop until you turn one on. Code: [`src/OwnerWidgets.cs`](src/OwnerWidgets.cs).
- **Those three stay quiet until you turn one on.** World clocks does not use the network. Crypto + trending then requests `https://api.coingecko.com/api/v3/simple/price?ids=bitcoin,ethereum&vs_currencies=usd` and `https://api.coingecko.com/api/v3/search/trending`. GitHub repo stats then requests `https://api.github.com/repos/MatanBoo/DeskPods`. The user-agent is `DeskPods-CommunityWidget/1`. Turning the widget off stops that connection.
- **GitHub update controls are hidden.** Settings shows the version and says the Microsoft Store delivers updates. The app does not check GitHub Releases.

## Optional online widgets

Widgets that use the internet are off until you add them and turn them on. On a fresh install, only the clock and the calendar are on, and both work without a network.

While a widget below is on, it connects on its own so it can refresh. Turn the widget off and that connection stops. Requests use HTTPS unless a line below says otherwise. The shared widget user-agent is `Mozilla/5.0 (Windows NT 10.0; Win64; x64) DeskPods-Widgets`, except where a different one is named.

### News

When the News widget is on, it downloads an RSS or Atom feed about every 15 minutes.

The built-in feeds are:

| Feed | Address |
| --- | --- |
| Ynet (default when the app language is Hebrew) | `https://www.ynet.co.il/Integration/StoryRss2.xml` |
| BBC News world (default for every other language) | `https://feeds.bbci.co.uk/news/world/rss.xml` |
| The Times of Israel | `https://www.timesofisrael.com/feed/` |
| The Verge | `https://www.theverge.com/rss/index.xml` |
| Hacker News | `https://hnrss.org/frontpage` |

You can type another feed address. The app accepts `http://` and `https://`. A click on a headline opens that article in your browser. DeskPods does not send which headlines you read. Code: [`src/WidgetsV14Data.cs`](src/WidgetsV14Data.cs) (`News`).

### Radio

Nothing is downloaded until you search or press play.

- **Search** and **Popular in Israel** ask the [Radio Browser](https://www.radio-browser.info/) directory at `https://all.api.radio-browser.info`. A search sends the text you typed. **Popular in Israel** sends the fixed country code `IL`. DeskPods does not detect your country for this.
- **Play** opens the station's stream address in Windows' media player. That address can be `http://` or `https://`, and it is whatever the directory returned. Audio goes from the station to your PC. DeskPods does not record it.

Code: [`src/WidgetsV14Data.cs`](src/WidgetsV14Data.cs) (`RadioDir`) and [`src/WidgetsV14.cs`](src/WidgetsV14.cs) (`RadioWidget`).

### Emergency alerts

The Emergency alerts widget reads one public feed, every 3 seconds, from Israel's Home Front Command (Pikud HaOref):

`https://www.oref.org.il/WarningMessages/alert/alerts.json`

The request also sends `Referer: https://www.oref.org.il/` and `X-Requested-With: XMLHttpRequest`, which that feed expects. DeskPods does not detect your country and does not choose a different source. The in-app note says this feed answers from an internet connection in Israel. Place names you type stay on this PC and are used only to decide which alerts to highlight and whether to play a sound. An empty list means "the whole country" inside that feed. This widget does not replace the official Home Front Command app. Code: [`src/WidgetsV14Data.cs`](src/WidgetsV14Data.cs) (`Oref`).

### Discord

Two checks stay on this PC: whether a Discord process is running, and whether Windows says Discord is using the microphone. Neither is sent anywhere.

If you paste a server id, the widget also requests that server's public widget about every 2 minutes:

`https://discord.com/api/guilds/<server id>/widget.json`

No Discord login, token, or password is sent. The server admin has to enable the public widget or Discord returns an error. The answer can include the server name, how many people are shown as online, and the usernames, status, and game names that Discord publishes on that widget. Code: [`src/WidgetsV14Data.cs`](src/WidgetsV14Data.cs) (`DiscordInfo`).

### Steam

The Steam widget is separate from the Games folder. Games, play time, and achievements are read from Steam's files on this PC and are not uploaded.

Two parts use the network. Both are included when you turn the widget on, and each can be switched off on the widget:

- **Friends online**, about every 3 minutes: a GET of your public friends page, `https://steamcommunity.com/profiles/<SteamID64>/friends/`. The SteamID64 is calculated from the Steam account id already stored on this PC. No password, cookie, or API key is sent. If the friends list is private, Steam does not return it and the widget says so. The page can include friend names and the game a public profile says they are playing.
- **Wishlist sales**, about every 6 hours: `https://api.steampowered.com/IWishlistService/GetWishlist/v1/?steamid=<SteamID64>`, then price and name lookups at `https://store.steampowered.com/api/appdetails` for app ids on that wishlist. Only games Steam reports as discounted are kept.

A click that opens a Steam store page uses a `steam://` link, which Windows hands to the Steam client on this PC. Code: [`src/SteamFriends.cs`](src/SteamFriends.cs) and [`src/WidgetSteam.cs`](src/WidgetSteam.cs).

### Weather

When the Weather widget is on, it loads a forecast about every 20 minutes.

- **Forecast:** `https://api.open-meteo.com/v1/forecast` with the latitude, longitude, and the unit you chose (°C or °F). If Open-Meteo does not answer, the same coordinates go to `https://api.met.no/weatherapi/locationforecast/2.0/compact`. The MET Norway request uses the user-agent `DeskPods-Widgets/0.12 github.com/MatanBoo`, which that service asks apps to send. No API key is used.
- **Automatic place:** the widget's "use my internet address" switch starts on, but the widget itself does nothing until you turn the widget on. It then asks, in order, `https://ipwho.is/`, `https://ipinfo.io/json`, `https://get.geojs.io/v1/ip/geo.json`, and `https://freeipapi.com/api/json`, and keeps the first answer that includes a city. Those services see your IP address and return an approximate city and coordinates. The result is remembered in memory for about 3 hours. DeskPods does not use the Windows location permission and does not read GPS.
- **A city you type:** the name, and the app language, go to `https://geocoding-api.open-meteo.com/v1/search`. Choosing a result turns automatic place off and stores that city's coordinates locally.

Code: [`src/WidgetMisc.cs`](src/WidgetMisc.cs) (`Weather`).

### Stocks and crypto

When the Stocks widget is on, or you search or open a chart from it, DeskPods asks Yahoo Finance's public endpoints. No API key and no brokerage login.

- Quotes, about every 30 seconds, for the symbols on your list: `https://query1.finance.yahoo.com/v7/finance/spark`
- A chart: `https://query1.finance.yahoo.com/v8/finance/chart/<symbol>`
- Search: `https://query1.finance.yahoo.com/v1/finance/search` with the text you typed (Hebrew names of well-known Israeli issuers are translated on this PC before the request)

The default list, used only after you turn the widget on, is S&P 500, Apple, Tesla, Bitcoin, Ethereum, and USD/ILS. For a symbol ending in `-USD` or `-EUR` that Yahoo did not return, DeskPods asks `https://api.coinbase.com/v2/prices/<symbol>/spot` for a public spot price. Code: [`src/WidgetStocks.cs`](src/WidgetStocks.cs).

### Ping and network

When the Ping widget is on, about every 3 seconds it sends one ICMP ping and shows the round-trip time. The default target is `1.1.1.1`. You can pick `8.8.8.8`, `google.com`, or another host name or IP. Download and upload figures are computed from the byte counters of your own network adapter. The Wi-Fi network name is not read, and the counters are not sent anywhere. Code: [`src/WidgetsV14Data.cs`](src/WidgetsV14Data.cs) (`NetProbe`).

### Widgets that stay on this PC

These do not open a network connection, including when they are on: clock, calendar, music (the Windows session that is already playing), PC performance, notes, timer, listening summary, world clocks, camera and microphone status, recent downloads, accessory battery, screenshot and recording, water tracker, word and quote of the day, daily habits, and cooking timer. The listening summary is a local file, `listening.tsv`. Camera and microphone status is read from Windows on this PC so you can see which app is using them and mute the microphone. It is not uploaded.

## Games folder

The Games folder is off until you turn it on. While it is on, DeskPods reads installed games from Steam, Epic, and Xbox on this PC. That scan does not use the internet. Play, store, verify, and uninstall actions open `steam://` or other local launcher links. They are handled by the launcher on this PC.

**Download missing game art** is a separate switch, also off by default. When it is on and a Steam game has no cover on this PC, DeskPods downloads each missing image once:

- `https://cdn.akamai.steamstatic.com/steam/apps/<app id>/library_600x900.jpg`
- `https://cdn.akamai.steamstatic.com/steam/apps/<app id>/library_hero.jpg`

The address contains the game's public Steam app id. The user-agent is `DeskPods/<version>`. The file is saved under DeskPods' `games\art` folder and is not sent on. Turning the Games folder off deletes that games data, including downloaded art, and turns the download switch off. Code: [`src/GamesUi.cs`](src/GamesUi.cs).

## Widget Store and community catalog

Official widgets are already inside `DeskPods.exe`. Adding one does not download the widget.

Opening the Widget Store requests the public star count of repositories shown in the list, so the list can be sorted. Official widgets all point at `https://api.github.com/repos/MatanBoo/DeskPods`. The user-agent is `DeskPods-Store/1`. The count is cached on this PC for 6 hours. A Microsoft Store build has no widget store, so it does not request this star count.

Opening a widget's details page downloads the creator's public avatar from `https://github.com/<user>.png` and, for a community widget, its logo and screenshots. Images are cached under `cache\store` for about 7 days. A click on the creator's name, or on a video, opens that `https://github.com` or catalog address in your browser. Official screenshots are stored inside the program and are not downloaded.

### Community catalog (not in the Microsoft Store build)

In a direct or GitHub build, community widgets are off until you open the community section and accept the warning. The default catalog is:

`https://raw.githubusercontent.com/MatanBoo/DeskPods-Widgets/main/index.json`

DeskPods then downloads each listed `widget.json` from that same site over HTTPS. You can point the catalog box at another HTTPS address. If you have installed at least one community widget, DeskPods also re-reads the catalog in the background, once shortly after startup and then about every 6 hours, to replace an installed package whose checksum matches a newer published version. A Microsoft Store build does not do any of this.

A community widget is a JSON description. It cannot run code or read your files. If you turn it on, it may HTTPS GET the addresses declared in its own `network` list (public hosts only, no redirects). The user-agent is `DeskPods-CommunityWidget/1`. The official catalog includes, among others, a widget that reads Bitcoin and Ethereum prices and trending coins from `api.coingecko.com`, and a widget that reads public repository facts from `api.github.com/repos/MatanBoo/DeskPods`. A community world-clocks package in that catalog does not declare a network host. Any other community widget connects only to the hosts written in its package, which you can read before you download it.

Code: [`src/WidgetCommunity.cs`](src/WidgetCommunity.cs) and [`src/WidgetStoreApp.cs`](src/WidgetStoreApp.cs).

## Third-party services

When a feature above runs, your PC connects straight to that service. DeskPods does not sit in the middle, does not keep a copy of the response on a server, and does not combine it with data from other people.

The service sees what any HTTPS client would send from your network: your IP address, the time of the request, the user-agent named above, and the contents of that request (for example a city name, a stock symbol, a feed address, or a Steam id). How that service stores the connection is covered by its own privacy policy, not by DeskPods. DeskPods does not sell or share this information, because it never receives it on a server of its own.

## Local storage and your controls

DeskPods keeps its files in one folder:

- beside `DeskPods.exe`, when that folder is writable (a portable copy), or
- `%LOCALAPPDATA%\DeskPods` otherwise (including a normal per-user install).

That folder holds `settings.json`, `widgets.json`, your folder list, the Games folder cache, installed community widget files, the store image cache, `listening.tsv`, and small backups made before a version change. Locked-folder vaults are encrypted on this PC, inside the folder on your Desktop or, for an older vault, under `%LOCALAPPDATA%\DeskPods\vaults`. They are not uploaded.

DeskPods' own windows signal each other with local Windows events (`Local\DeskPods…`). Those events stay on this PC.

You can stop every connection:

- Turn off **Automatic updates**, and do not click **Check for updates** or **Choose a version**.
- Turn off a widget, or remove it in the Widget Store. Its requests stop.
- In the Steam widget, switch off **Friends online** and **Wishlist sales**.
- In Weather, pick a city yourself to stop the IP-address lookup. Turn the widget off to stop forecasts.
- Turn off **Download missing game art**. Turn off the Games folder to delete DeskPods' games cache.
- Do not open the community section. In a Store build that section is already absent.
- Remove an installed community widget to delete its package and stop its requests.

**Uninstall.** *Settings → Reset Windows & Uninstall*, `DeskPods.exe --uninstall`, or the installer's **Uninstall Completely** restores the normal Windows desktop and removes DeskPods. **Remove all app files and settings** is on by default and deletes the DeskPods data folder. Your own files and the folders on your Desktop are left in place. Uninstalling a Microsoft Store package removes the package; Windows removes that package's app data with it.

The installer does not connect to the internet. The GitHub address stored in the Windows Apps entry is a link for you to open. It is not a request the installer sends.

## Contact

Questions and corrections: [GitHub Issues](https://github.com/MatanBoo/DeskPods/issues).

Security reports: [SECURITY.md](SECURITY.md#reporting-a-vulnerability).

Effective date: December 2026. Last updated: December 17, 2026.
