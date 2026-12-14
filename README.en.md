<p align="right"><a href="https://github.com/GranthaSangraha/Advaita-GranthaaH#readme">अ ↔ <strong>A</strong></a></p>

# अद्वैतग्रन्थाः (Advaita GranthaaH)

100% offline study and reading application for **Advaita Vedanta** (`प्रस्थानत्रयी`, `प्रकरणग्रन्थाः`, `स्तोत्राणि`, and `शिष्यग्रन्थाः`) — **40 Sanskrit texts** and their classical commentaries, built natively for **macOS** (SwiftUI + CoreText), **Windows** (WPF + .NET 8), and **Android** (Kotlin + Jetpack Compose).

**Website & Downloads:** https://advaita-granthaah.github.io/

---

## What's new in v1.0.38

- **Classical visarga everywhere** — the bundled serif is now **Eczar** on Android, macOS and Windows: no head-line through the visarga dots, and a real द्भ conjunct in bold.
- **A ṭīkā shows only its own text** — verses a commentary doesn't cover have no commentary block (the Bṛhadāraṇyaka Vārtika no longer borrows Ānandagiri's words).
- **Android tabbed panels** — the reader's ⋮ opens Font/Color tabs with typeface, sizes, theme and brightness, live over the page; the library ⋮ carries language, interface text and theme. Layers live only in the chips under the top bar.
- **Reset circles** beside text size, line spacing and sepia warmth on all three platforms — one tap restores the default.
- **Where you stopped** — per-book progress in the library naming the exact place in the grantha's own words; search lands on the very word, in the ṭīkā it was found in.
- **Windows** — in-app updater, per-occurrence search highlights, interface scaling.

---

## UI Demo Video

https://github.com/user-attachments/assets/f23a0cd2-3745-4d30-9113-bb0a47c70e52

---

## Screenshots

| macOS — Side-by-Side (`पार्श्वे`) Reader (Sepia `पत्रम्`) | macOS — Library Index (Light `शुक्लम्`) |
| :---: | :---: |
| ![macOS Reader Sepia](https://advaita-granthaah.github.io/screenshots/macos-reader-sepia.png) | ![macOS Library Light](https://advaita-granthaah.github.io/screenshots/macos-library-light.png) |

| Windows — Native WPF Reader (Dark `रात्रिः`) | Android — Phone & Tablet Two-Pane (`पार्श्वे`) |
| :---: | :---: |
| ![Windows Reader Dark](https://advaita-granthaah.github.io/screenshots/windows-reader-dark.png) | ![Android Phone and Tablet](https://advaita-granthaah.github.io/screenshots/android-phone-tablet.png) |

---

## Platforms & Architecture

### macOS (`macos-swift/`)
- **Apple Native Single-Process App**: Built with Swift, SwiftUI, AppKit, and system `libsqlite3`.
- **Devanagari Typography**: Uses Apple CoreText with **Kohinoor Devanagari** for traditional Sanskrit conjunct shaping (`ब्रह्मसूत्राणि`, `द्वितीयोऽध्यायः`, `शङ्कर`, `त्त्व`, `ङ्ख`).
- **Low Memory Footprint**: Native `LazyVStack` + `ScrollViewReader` with Pada-scoped rendering and automatic long-prose chunking.
- **Shortcuts**: `⌘F` (Search), `⌘N` (New Window), `⌘1` / `⌘2` / `⌘3` (Sepia / Light / Dark), `⌘+` / `⌘-` (Font Size).
- **Install via Homebrew**:
  ```bash
  brew install --cask GranthaSangraha/tap/advaita-granthaah
  ```
  To upgrade later: `brew update && brew upgrade --cask advaita-granthaah` *(Run the `xattr` command below once if macOS Gatekeeper blocks first launch.)*
- **Installing Prebuilt `.dmg` (Gatekeeper Notice)**: The macOS release is **not signed with an Apple Developer ID or notarized by Apple**, so macOS Gatekeeper quarantines downloaded `.dmg` / `.app` files and may say `"Advaita GranthaaH.app" is damaged` or `"cannot be verified"`. After dragging `Advaita GranthaaH.app` to **Applications**, remove the quarantine attribute once in Terminal:
  ```bash
  xattr -cr "/Applications/Advaita GranthaaH.app"
  ```
  *(Alternatively, open **System Settings → Privacy & Security** and click **Open Anyway**.)*

### Windows (`windows-native/`)
- **Windows Native WPF App (.NET 8)**: Clean solution split into `AdvaitaGranthaaH.Core`, `AdvaitaGranthaaH.Wpf`, and `AdvaitaGranthaaH.Tests` using `Microsoft.Data.Sqlite`.
- **Installer & Portable Mode (`installer.iss`)**: Single-file Inno Setup installer (`Advaita.GranthaaH_<version>_win-x64-setup.exe`) offering:
  - **Standard Install (Program Files)**: Creates Start Menu/Desktop shortcuts and stores user data in `%LocalAppData%\AdvaitaGranthaaH\user_data.sqlite`.
  - **Portable Mode**: Self-contained folder with `portable.marker`, keeping `user_data.sqlite` alongside `AdvaitaGranthaaH.exe`.
- **Shortcuts**: `Ctrl+F` (Search), `Ctrl+N` (New Window), `Ctrl+1` / `Ctrl+2` / `Ctrl+3` (Sepia / Light / Dark), `Ctrl+` / `Ctrl-` (Font Size).
- **Installing Prebuilt `setup.exe` (SmartScreen Notice)**: The Windows installer is **not Authenticode-signed** with a commercial code-signing certificate, so **Windows Defender SmartScreen** may display `"Windows protected your PC"` (*Unknown publisher*). Click **More info → Run anyway** to proceed (or unblock the downloaded file in PowerShell via `Unblock-File .\Advaita.GranthaaH_*_win-x64-setup.exe`).

### Android (`android/`)
- **Kotlin + Jetpack Compose**: 100% offline, zero-permission Android reader (`com.advaitagranthaah.reader`) with pure Sanskrit UI, bundled JSON corpus, bookmarks, and welcome tour.
- **Installing Prebuilt `.apk` (Sideloading & Play Protect Notice)**: Because the APK is distributed directly via GitHub Releases rather than the Google Play Store, Android will prompt you to allow **"Install unknown apps"** for your browser or file manager, and **Google Play Protect** may show an unverified-developer prompt (tap **More details → Install anyway**). The APK is signed with a persistent release key (for in-place updates) and declares **zero Android permissions**.

---

## Study Features (macOS, Windows & Android)

- **100% Sanskrit UI**: Exact Sanskrit division units across all 40 granthas (`विभागः`, `खण्डः`, `प्रश्नः`, `मुण्डकम्`, `प्रकरणम्`, `वल्ली`, `अध्यायः`, `परिच्छेदः`, `सूत्रम्`, `स्तोत्रम्`).
- **3-Pane Reader + `पार्श्वे` (Side-by-Side)**: Simultaneous Moola, Bhashya, and selectable Teeka views (`रत्नप्रभा`, `न्यायनिर्णयः`, `भामतीव्याख्या`, `पञ्चपादिका`, `आनन्दगिरिटीका`, `बृहदारण्यकवार्तिकम्`, `वनमालाव्याख्या`, `तैत्तिरीयवार्तिकम्`, etc.), including responsive tablet/desktop layouts.
- **Hierarchical Navigation**: Chapter pills, Pada pills (`प्रथमः पादः` .. `चतुर्थः पादः`), Adhikarana badges, and `↑` / `↓` jump arrows at every level.
- **Instant Offline Search**: Devanagari matra-aware full-text search across all 40 texts (SQLite FTS5 on macOS/Windows, full-text in-memory search on Android) with highlighted snippets and whole-corpus or current-book filtering.
- **Themes & Typography (`अआ`)**: System-matched `स्वतः` default, `पत्रम्` (Sepia with Warmth slider), `शुक्लम्` (Light), and `रात्रिः` (Dark), plus font size and line spacing controls.
- **Bookmarks, Citation Copy & Welcome Tour**: Multi-window on macOS/Windows, zero-permission offline APK on Android, copy with citation, bookmarks (`चिह्नितानि`), and 6-step Sanskrit Welcome Tour (`स्वागत-परिचयः`).

---

## Building Locally

### macOS
```bash
bash scripts/package_macos.sh --install
# Or universal .app + .dmg:
bash scripts/package_macos.sh --universal --dmg
```

### Windows
```powershell
dotnet test windows-native/AdvaitaGranthaaH.Tests/AdvaitaGranthaaH.Tests.csproj -c Release
dotnet publish windows-native/AdvaitaGranthaaH.Wpf/AdvaitaGranthaaH.Wpf.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist/win-x64
```

### Android
```bash
python3 scripts/export_corpus_json.py --db resources/corpus.sqlite --out-dir android/app/src/main/assets/advaita_granthaah
cd android && gradle assembleDebug
```

---

## Corpus Pipeline & Unified Releases

- `scripts/fetch_advaita_sharada.py` — Unified scraper fetching all texts + commentaries and merging curated texts in `scripts/curated/` (`--out-dir` defaults to `corpus_json/`, which is gitignored). Run manually only when refreshing the corpus, then rebuild `resources/corpus.sqlite` with `scripts/build_corpus_db.py`.
- `scripts/export_corpus_json.py` — Exports the committed `resources/corpus.sqlite` into JSON assets for Android builds (`release.yml`), avoiding per-release scraping and keeping `resources/corpus.sqlite` as the single committed source of truth.
- `scripts/build_corpus_db.py` — Indexes the corpus into `resources/corpus.sqlite` (SQLite FTS5 with Devanagari `tokenchars`).
- `VERSION` — Single source of truth for unified version numbers across macOS, Windows, and Android.
- `.github/workflows/release.yml` — Tagging `v<VERSION>` (or triggering via `workflow_dispatch`) builds `.dmg` (macOS), `setup.exe` (Windows), and `.apk` (Android) in parallel and publishes them to one unified GitHub Release.
- `scripts/release_macos.sh` / `scripts/release_windows.ps1` — Optional local build & upload scripts.

---

## Attribution & Non-Commercial Notice

- All Sanskrit texts and classical commentaries are sourced from<br>
  **[Advaita Sharada (Sri Sringeri Sharada Peetham)](https://advaitasharada.sringeri.net/)** and curated public-domain Devanagari editions (*Śrī Viṣṇu Sahasranāma Stotram & Śāṅkara Bhāṣyam* via Sri Vani Vilas Press / Ambuda & Sanskrit Wikisource).
- **Advaita GranthaaH** is a free, open-source, non-commercial study and reading tool.

---

## License

Released under the [MIT License](LICENSE).
