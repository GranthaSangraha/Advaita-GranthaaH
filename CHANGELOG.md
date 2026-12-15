# Changelog

All notable changes to Advaita GranthaaH. Newest first.

## v1.0.38 — 2026-12-14

### Reading
- **Classical visarga, every platform**: the bundled serif is now **Eczar** (Android, macOS, Windows) — the head-line no longer runs through the visarga dots, and bold sets a real द्भ conjunct.
- **A ṭīkā shows only its own text**: verses a commentary does not cover simply have no commentary block (fixes the Bṛhadāraṇyaka Vārtika showing Ānandagiri's words under its heading).
- **Contents pane, all platforms**: a letter per level with the numbers in little boxes; it follows the page, its numbers filter the list (Android), and opening a place lands exactly on its verse — including after jumps between chapters.
- **Where you stopped, in the text's own words**: per-book progress in the library on all three platforms; the Continue card and progress lines name the chapter, section and verse in the grantha's own unit, and resume opens on that verse.
- **Search that lands on the word**: every occurrence (no cap), grouped hits, the found words marked in the page, and opening a hit scrolls to the exact line in the ṭīkā it was found in — across granthas too. Whole-corpus search is memory-bounded and stops when a newer query starts.
- **Rotation follows the phone in the reader** (Android): under Auto, a clear sideways hold rotates to landscape by itself (debounced; diagonal holds ignored) even against a system rotation lock; under Portrait, a floating button appears when sideways — tap for landscape, turn upright to return.
- **Corpus text normalized at build**: daṇḍa spacing kept unbreakable, gloss dashes and hyphens regularized, verse numbers kept as one unit, prose joined.
- **Typography polish**: break hyphens drawn on the line's own baseline and only with two characters on each side; two-line top bars size to the chosen face instead of clipping the count line; macOS columns flow independently with a half-line paragraph gap; corpus line breaks wrap as spaces.
- The typeface choice (bundled serif vs device face) now governs the whole interface's scripture text, not just the page (Android).

### Settings & display
- **Reset circles everywhere**: text size, line spacing and sepia warmth carry the clockwise reset beside the value on Android, macOS and Windows — dimmed at the default, one tap restores it.
- **Android tabbed overflow panels**: the reader's ⋮ opens a Font/Color tabbed panel (typeface, sizes, interface text; theme, warmth, brightness) live over the page; the library ⋮ carries language, interface text and theme. Layers live only in the chips under the reader's top bar.
- **Settings top rearranged**: Language and Typeface sit side-by-side in compact columns; the More section lays out as a crash-report row plus icon-only circles (Welcome, Updates, Website, GitHub).
- **Roomier landscape reading** (Android): the Layers chips move into the top bar in landscape (no separate row) and the bottom bar thins to a single-line centre.
- The settings sheet gains a **More** section (Welcome, Updates, Save crash report, Website, GitHub); its fixed sample preview card is gone — changes show live in the reader.
- **Hide-top-bar defaults on** (Android; still a settings switch).
- Interface text size option (100/110/120%) on Android and Windows; the language switch is reachable in the sheet as well as in the dots.
- **इतरे ग्रन्थाः** heading replaces शिष्यग्रन्थाः on all platforms (following the Sringeri listing), English “Other Granthas”.
- Unstarted granthas no longer show a “Not opened yet” line.

### macOS & Windows
- Eczar bundled in four weights; the display panel loses its dead sample line.
- Windows: in-app updater, per-occurrence search with highlights, interface scaling.
- macOS: paragraph gap follows the line spacing; side-by-side columns flow independently.

### Infrastructure
- Alpha/beta APK workflows with ephemeral signing, a debug-size guard, and docs-only pushes ignored on beta.

## v1.0.37 — 2026-12-09

### Reading
- **Continuous, jerk-free scrolling across chapters** on macOS, Windows and Android: one flat list of all content with inline chapter headings; the sidebar/TOC, chapter/pada pills and active highlight follow the scroll. No sentinels, no auto-advance, no boundary jumps.
- **Android Phase 1 reading UI**: merged top bar, immersive bottom bar, tap zones, opt-in volume-key paging, keep-screen-on, orientation lock, in-reader brightness, one Settings surface, and a bookmark sheet in the reader.
- **Continue resumes the exact verse** (book + chapter + entry), not the chapter start.
- Sepia warmth **reset beside the value**; page-turn animation is **off by default**.

### Copy & save
- Short press copies the **visible text**.
- Long press offers scopes: whole mantra, mantra + selected commentary, the whole **pada/brahmana**, and the whole **adhyaya/khanda** — labelled with the text's own division word.
- Oversized copies offer a **smaller scope** or **Save as .txt** (Android document picker, no new permission).

### macOS & Windows
- macOS: in-app **stable-channel updater** (SHA-256 verified), UI language switch, sepia/light/dark themes, grouped reader toolbar, sidebar footer.
- Windows: WPF parity with the macOS reader — language switch, continuous scroll, sidebar follow, bookmark/copy behavior.
- Both: Devanagari typography, offline SQLite corpus, zero network at runtime.

### Infrastructure
- Unified release workflow (macOS universal DMG, Windows installer, Android APK) with `SHA256SUMS.txt` and automatic Homebrew cask bump.
- Gradle build cache + parallel builds; beta workflow cancels superseded runs.
