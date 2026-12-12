import SwiftUI
import AppKit

/// One row of the flat, whole-book reader list: a chapter's entry paired with
/// the chapter it belongs to, so the reader can scroll across chapter
/// boundaries without reloading a chapter at a time.
struct FlatEntry: Equatable {
    let chapterNumber: Int
    let entry: EntryRecord
}

final class AppModel: ObservableObject {
    let db = AppDatabase()

    @Published var catalog: [BookSummary] = []
    @Published var bookmarks: [BookmarkItem] = []
    @Published var readingState: ReadingState?
    /// How far every book has been read, for the bars in the library.
    @Published var bookProgress: [String: BookProgress] = [:]
    @Published var prefs: UserPrefs

    @Published var activeCollection: String = "prasthana"
    @Published var libraryFilter: String = ""
    @Published var showBookmarks: Bool = false

    @Published var activeBook: BookSummary?
    @Published var chapters: [ChapterSummary] = []
    @Published var activeChapterNum: Int = 1
    @Published var padas: [String] = []
    @Published var activePada: String = ""
    @Published var toc: [TocItem] = []
    @Published var flatEntries: [FlatEntry] = []
    @Published var activeEntryIndex: Int = 0
    @Published var scrollTargetIndex: Int?
    /// When the grantha was opened. A frame that reports the top of the page
    /// is delivered in the first moments after it, before a jump has landed,
    /// and taking it for the place would move both the record and the page.
    private var openedAt: Date = .distantPast

    /// The last place the reader was asked to show, whether or not it is still
    /// a change: opening the verse it is already on has to jump again, and a
    /// value that is cleared before being set again is not seen as a change.
    private(set) var lastScrollRequest: Int?
    /// Counts the jumps asked for. A place is not a change when it is asked
    /// for twice, so the count is what the page watches: opening the same
    /// verse again always moves it.
    @Published private(set) var scrollRequestToken: Int = 0

    @Published var showToc: Bool = true
    @Published var sideBySide: Bool = true
    @Published var showMoola: Bool = true
    @Published var showBhashya: Bool = true
    @Published var showTeeka: Bool = true
    @Published var activeTeekaId: String = ""

    @Published var showAaPanel: Bool = false
    @Published var showSearchSheet: Bool = false
    /// The words around the match that was opened, shown at the head of the
    /// verse so the reader does not have to hunt for it in a long ṭīkā.
    @Published var openHitSnippet: String?
    /// The verse and the piece of it that hold the words that were opened.
    @Published var openHitEntryId: String?
    @Published var hitChunkId: String?
    /// How far into that piece the word sits (0 at its start, 1 at its end), so
    /// the page lands on the word and not on the top of a long paragraph.
    @Published var hitChunkFraction: Double = 0.5
    /// Bumped each time a verse is opened from the search. Opening the same
    /// result twice has to jump again, and a value that does not change is not
    /// a change the reader reacts to.
    @Published var hitScrollToken: Int = 0

    /// A search can be minimized to a small floating bar, which stays open
    /// while the page is used, and comes back on a click.
    @Published var searchMinimized: Bool = false

    /// Where the reader has dragged the minimized search.
    @Published var searchBarPosition: CGSize = .zero
    @Published var searchBarDragging: CGSize = .zero

    /// Opening the search from anywhere brings it back, even if it was
    /// minimized, so the icon in the bar always shows the answer.
    func openSearch() {
        searchMinimized = false
        showSearchSheet = true
    }
    @Published var searchQuery: String = ""
    @Published var searchCurrentBookOnly: Bool = false
    @Published var searchElapsedMs: Double = 0
    @Published var searchHits: [SearchHit] = []

    /// True while a scan is running, so the window says so instead of looking
    /// frozen on a big text.
    @Published var isSearching = false

    /// How many verses those occurrences sit in, as the Android reader counts it.
    var searchVerseCount: Int {
        Set(searchHits.map { "\($0.bookId)-\($0.chapterNumber)-\($0.entryIndex)" }).count
    }

    @Published var tourStep: Int?
    @Published var toastMsg: String = ""

    init() {
        let p = db.getPrefs()
        self.prefs = p
        // The page's face, before anything is drawn.
        GranthaFace.scripture = p.granthaFont ? GranthaFace.serif : GranthaFace.device
        L10n.set(p.lang)
        self.catalog = db.getCatalog()
        self.bookmarks = db.getBookmarks()
        self.readingState = db.getReadingState()
        self.bookProgress = db.getBookProgress()
        self.tourStep = p.tourCompleted ? nil : 0
    }

    func savePrefs() {
        db.savePrefs(prefs)
    }

    /// The page's face: the bundled serif, or the device's own Devanagari.
    /// Only the scripture changes; the chrome keeps the device's face.
    func setGranthaFont(_ on: Bool) {
        guard prefs.granthaFont != on else { return }
        prefs.granthaFont = on
        GranthaFace.scripture = on ? GranthaFace.serif : GranthaFace.device
        savePrefs()
        NotificationCenter.default.post(name: .uiLanguageChanged, object: nil)
    }

    func setLanguage(_ language: UILanguage) {
        guard prefs.uiLanguage != language.rawValue else { return }
        prefs.uiLanguage = language.rawValue
        L10n.set(language)
        savePrefs()
        NotificationCenter.default.post(name: .uiLanguageChanged, object: nil)
    }

    /// `layerId` is the ṭīkā a search hit was found in: opening such a hit
    /// shows that ṭīkā, which may not be the one open before, or may be off.
    /// `matchIndex` is which occurrence in that layer the result stood for, so
    /// two results on the same word in one verse open on their own places.
    func openBook(
        _ bookId: String,
        chapter: Int? = nil,
        entryIndex: Int = 0,
        entryId: String? = nil,
        layerId: String? = nil,
        layer: String? = nil,
        matchIndex: Int = 0
    ) {
        guard let book = catalog.first(where: { $0.id == bookId }) else { return }
        activeBook = book
        showBookmarks = false
        chapters = db.getChapters(bookId: bookId)
        if let layerId, !layerId.isEmpty {
            activeTeekaId = layerId
            showTeeka = true
        } else {
            activeTeekaId = book.teekaOptions.first?.id ?? ""
        }
        if layer == "Bhashya" { showBhashya = true }
        if layer == "Moola" { showMoola = true }
        openHitSnippet = nil
        hitChunkId = nil
        openHitEntryId = nil
        openedAt = Date()

        // Load every chapter's entries once into one flat, continuous list so the
        // reader can scroll across chapter boundaries without reloading.
        var flat: [FlatEntry] = []
        for ch in chapters {
            for entry in db.getChapterEntries(bookId: bookId, chapterNumber: ch.number) {
                flat.append(FlatEntry(chapterNumber: ch.number, entry: entry))
            }
        }
        flatEntries = flat

        // Which piece of the verse the match is in. It has to be looked up in
        // the list built above: the verse is in the book that is opening, not in
        // the one that was open before it, which is still what a lookup before
        // this point would search.
        let verse = flat.first {
            if let entryId { return $0.entry.entryId == entryId }
            return $0.chapterNumber == (chapter ?? 1) && $0.entry.entryIndex == entryIndex
        }?.entry
        if let verse {
            openHitEntryId = verse.entryId
            let layerText: String
            if layer == "Moola" {
                layerText = verse.moola
            } else if layer == "Bhashya" {
                layerText = verse.bhashya
            } else if let layerId {
                layerText = verse.teekas[layerId] ?? ""
            } else {
                layerText = ""
            }
            let query = searchQuery.trimmingCharacters(in: .whitespacesAndNewlines)
            // The mūla of a verse is drawn whole at the head of its card, so
            // the verse itself is already the anchor; only a bhāṣya or a ṭīkā
            // runs on for pages and needs the piece found for it.
            if layer != "Moola", !layerText.isEmpty, !query.isEmpty,
               let piece = DevaChunks.piece(holding: matchIndex, of: query, in: layerText) {
                hitChunkId = "hit-\(verse.entryId)-\(piece.index)"
                hitChunkFraction = piece.fraction
            }
        }

        // The verse is what the library's card names: without it the reader
        // would open the grantha at its first verse, whatever the bar said.
        var targetChap = chapter ?? chapters.first?.number ?? 1
        var targetEntry = entryIndex
        if let entryId, let at = flat.firstIndex(where: { $0.entry.entryId == entryId }) {
            targetChap = flat[at].chapterNumber
            targetEntry = flat[at].entry.entryIndex
        }
        loadReadingPosition(chapter: targetChap, entryIndex: targetEntry, scroll: true)
        // After the verse is on the page: the reader now opens the piece the
        // match is in, and lands on the word.
        hitScrollToken += 1
    }

    /// Move the reading position to a chapter/entry, refresh the sidebar, and
    /// (for a real navigation) scroll the flat reader to it.
    private func loadReadingPosition(chapter: Int, entryIndex: Int, scroll: Bool) {
        refreshSidebar(chapterNumber: chapter, entryIndex: entryIndex, padaHint: nil)
        activeEntryIndex = entryIndex
        if scroll, let idx = flatIndexOfEntry(chapterNumber: chapter, entryIndex: entryIndex) {
            requestScroll(to: idx)
        }
        saveReadingState(chapter: chapter, entryIndex: entryIndex)
    }

    /// Rebuild the chapter's toc + pada pills and pick the active pada.
    private func refreshSidebar(chapterNumber: Int, entryIndex: Int, padaHint: String?) {
        activeChapterNum = chapterNumber
        toc = db.getChapterToc(bookId: activeBook?.id ?? "", chapterNumber: chapterNumber)
        var seenPadas: [String] = []
        for item in toc where !item.subSection.isEmpty {
            if !seenPadas.contains(item.subSection) {
                seenPadas.append(item.subSection)
            }
        }
        padas = seenPadas
        if let hint = padaHint, !hint.isEmpty {
            activePada = hint
        } else {
            activePada = toc.first(where: { $0.entryIndex == entryIndex })?.subSection ?? seenPadas.first ?? ""
        }
    }

    /// Flat index of a chapter-local (chapter, entryIndex) position.
    func flatIndexOfEntry(chapterNumber: Int, entryIndex: Int) -> Int? {
        flatEntries.firstIndex { $0.chapterNumber == chapterNumber && $0.entry.entryIndex == entryIndex }
    }

    private func firstFlatIndexOfChapter(_ chapterNumber: Int) -> Int? {
        flatEntries.firstIndex { $0.chapterNumber == chapterNumber }
    }

    /// Ask the reader to scroll to a flat index. Forces the change notification
    /// when re-selecting the current target so a jump is never swallowed.
    private func requestScroll(to flatIndex: Int) {
        guard flatIndex >= 0, flatIndex < flatEntries.count else { return }
        lastScrollRequest = flatIndex
        scrollRequestToken += 1
        if scrollTargetIndex == flatIndex {
            scrollTargetIndex = nil
            DispatchQueue.main.async { [weak self] in
                guard let self, self.scrollTargetIndex == nil else { return }
                self.scrollTargetIndex = flatIndex
            }
        } else {
            scrollTargetIndex = flatIndex
        }
    }

    private func saveReadingState(chapter: Int, entryIndex: Int) {
        guard let book = activeBook else { return }
        let rs = ReadingState(bookId: book.id, chapterNumber: chapter, entryIndex: entryIndex)
        if readingState != rs {
            db.saveReadingState(rs)
            readingState = rs
        }
        // How far the book has been read: the verse's place among its entries.
        // A verse is one entry, so its ordinal is the fraction read.
        if let flat = flatIndexOfEntry(chapterNumber: chapter, entryIndex: entryIndex), !flatEntries.isEmpty {
            let percent = max(1, min(100, ((flat + 1) * 100) / flatEntries.count))
            // Where it stopped, in the grantha's own units and short enough
            // for one line: १ अ. · १ ब्र. · २ मं.
            let verse = flatEntries[flat].entry
            let heading = PositionLabel.sa(
                chapterNumber: chapter,
                chapterUnit: SanskritFormat.divisionTerms(bookId: book.id, collection: book.collection).0,
                heading: verse.heading
            )
            let known = bookProgress[book.id]
            if known?.percent != percent || known?.heading != heading {
                db.saveBookProgress(
                    book.id,
                    chapter: chapter,
                    percent: percent,
                    heading: heading,
                    entryId: verse.entryId
                )
                bookProgress[book.id] = BookProgress(
                    chapter: chapter,
                    percent: percent,
                    heading: heading,
                    entryId: verse.entryId
                )
            }
        }
    }

    /// Record the place the page was opened at, once the jump has landed.
    ///
    /// The frame that reports the top of the page is delivered before a jump,
    /// even with the frames ignored: it was queued before, so it writes the top
    /// over the place the card named. The place the page was opened at is
    /// known, so it is written back after the jump — where reading is.
    func recordPlace(_ flatIndex: Int) {
        guard flatIndex >= 0, flatIndex < flatEntries.count else { return }
        let row = flatEntries[flatIndex]
        activeChapterNum = row.chapterNumber
        activeEntryIndex = row.entry.entryIndex
        saveReadingState(chapter: row.chapterNumber, entryIndex: row.entry.entryIndex)
    }

    /// Called by the reader as the user scrolls. Highlights the row at the top of
    /// the viewport, refreshes the sidebar when the visible chapter changes, and
    /// remembers the position — but never schedules a programmatic scroll.
    func noteVisibleFlatIndex(_ flatIndex: Int) {
        guard flatIndex >= 0, flatIndex < flatEntries.count else { return }
        // The first reports after an open come from the top of a page that has
        // not been jumped yet: they are not where reading is, and they put both
        // the record and the page back.
        guard Date().timeIntervalSince(openedAt) > 1.5 else { return }
        let row = flatEntries[flatIndex]

        if activeEntryIndex != row.entry.entryIndex {
            activeEntryIndex = row.entry.entryIndex
        }

        if row.chapterNumber != activeChapterNum {
            refreshSidebar(chapterNumber: row.chapterNumber, entryIndex: row.entry.entryIndex, padaHint: row.entry.subSection)
        } else if !row.entry.subSection.isEmpty, activePada != row.entry.subSection {
            activePada = row.entry.subSection
        }

        saveReadingState(chapter: row.chapterNumber, entryIndex: row.entry.entryIndex)
    }

    /// Jump to the entry at `flatIndex` (every sidebar / arrow jump goes here).
    func selectFlatEntry(_ flatIndex: Int) {
        guard flatIndex >= 0, flatIndex < flatEntries.count else { return }
        let row = flatEntries[flatIndex]
        activeEntryIndex = row.entry.entryIndex
        if row.chapterNumber != activeChapterNum {
            refreshSidebar(chapterNumber: row.chapterNumber, entryIndex: row.entry.entryIndex, padaHint: row.entry.subSection)
        } else if !row.entry.subSection.isEmpty {
            activePada = row.entry.subSection
        }
        requestScroll(to: flatIndex)
        saveReadingState(chapter: row.chapterNumber, entryIndex: row.entry.entryIndex)
    }

    func selectChapter(_ chapterNumber: Int) {
        guard let idx = firstFlatIndexOfChapter(chapterNumber) else { return }
        selectFlatEntry(idx)
    }

    func selectPada(_ pada: String) {
        activePada = pada
        if let first = toc.first(where: { $0.subSection == pada }),
           let idx = flatIndexOfEntry(chapterNumber: activeChapterNum, entryIndex: first.entryIndex) {
            selectFlatEntry(idx)
        }
    }

    func hasNextChapter() -> Bool {
        guard let idx = chapters.firstIndex(where: { $0.number == activeChapterNum }) else { return false }
        return idx + 1 < chapters.count
    }

    func hasPrevChapter() -> Bool {
        guard let idx = chapters.firstIndex(where: { $0.number == activeChapterNum }) else { return false }
        return idx > 0
    }

    func nextChapterNumber() -> Int? {
        guard let idx = chapters.firstIndex(where: { $0.number == activeChapterNum }), idx + 1 < chapters.count else { return nil }
        return chapters[idx + 1].number
    }

    func prevChapterNumber() -> Int? {
        guard let idx = chapters.firstIndex(where: { $0.number == activeChapterNum }), idx > 0 else { return nil }
        return chapters[idx - 1].number
    }

    func hasPrevEntry(flatIndex: Int) -> Bool {
        flatIndex > 0
    }

    func jumpToPrevEntry(flatIndex: Int) {
        guard flatIndex > 0, flatIndex < flatEntries.count else { return }
        selectFlatEntry(flatIndex - 1)
    }

    func prevAdhikaranaIndex(flatIndex: Int) -> Int? {
        guard flatIndex > 0, flatIndex < flatEntries.count else { return nil }
        let curAdh = flatEntries[flatIndex].entry.adhikarana
        var i = flatIndex - 1
        while i >= 0 {
            let adh = flatEntries[i].entry.adhikarana
            if !adh.isEmpty && adh != curAdh {
                // Jump to the first entry of that previous Adhikaranam.
                var start = i
                while start > 0 && flatEntries[start - 1].entry.adhikarana == adh {
                    start -= 1
                }
                return start
            }
            i -= 1
        }
        return nil
    }

    func hasPrevAdhikarana(flatIndex: Int) -> Bool {
        prevAdhikaranaIndex(flatIndex: flatIndex) != nil
    }

    func jumpToPrevAdhikarana(flatIndex: Int) {
        if let prevIdx = prevAdhikaranaIndex(flatIndex: flatIndex) {
            selectFlatEntry(prevIdx)
        }
    }

    func hasNextEntry(flatIndex: Int) -> Bool {
        flatIndex + 1 < flatEntries.count
    }

    func jumpToNextEntry(flatIndex: Int) {
        guard flatIndex + 1 < flatEntries.count else { return }
        selectFlatEntry(flatIndex + 1)
    }

    func nextAdhikaranaIndex(flatIndex: Int) -> Int? {
        guard flatIndex < flatEntries.count else { return nil }
        let curAdh = flatEntries[flatIndex].entry.adhikarana
        var i = flatIndex + 1
        while i < flatEntries.count {
            let adh = flatEntries[i].entry.adhikarana
            if !adh.isEmpty && adh != curAdh {
                return i
            }
            i += 1
        }
        return nil
    }

    func hasNextAdhikarana(flatIndex: Int) -> Bool {
        nextAdhikaranaIndex(flatIndex: flatIndex) != nil
    }

    func jumpToNextAdhikarana(flatIndex: Int) {
        if let nextIdx = nextAdhikaranaIndex(flatIndex: flatIndex) {
            selectFlatEntry(nextIdx)
        }
    }

    func hasNextSection() -> Bool {
        if let curIdx = padas.firstIndex(of: activePada), curIdx + 1 < padas.count {
            return true
        }
        return hasNextChapter()
    }

    func hasPrevSection() -> Bool {
        if let curIdx = padas.firstIndex(of: activePada), curIdx > 0 {
            return true
        }
        return hasPrevChapter()
    }

    func jumpToNextSection() {
        if let curIdx = padas.firstIndex(of: activePada), curIdx + 1 < padas.count {
            selectPada(padas[curIdx + 1])
        } else if let nextChap = nextChapterNumber() {
            selectChapter(nextChap)
        }
    }

    func jumpToPrevSection() {
        if let curIdx = padas.firstIndex(of: activePada), curIdx > 0 {
            selectPada(padas[curIdx - 1])
        } else if let prevChap = prevChapterNumber() {
            selectChapter(prevChap)
        }
    }

    func closeBookToLibrary() {
        activeBook = nil
        flatEntries = []
        toc = []
        padas = []
        chapters = []
    }

    /// Typing must not wait for the corpus. The search runs a moment after the
    /// last keystroke, on a queue of its own, and only the answer for the query
    /// that is still in the field is shown.
    private let searchQueue = DispatchQueue(label: "corpus.search")
    private var pendingSearch: DispatchWorkItem?

    func scheduleSearch(delay: TimeInterval = 0.08) {
        pendingSearch?.cancel()
        let work = DispatchWorkItem { [weak self] in self?.runSearch() }
        pendingSearch = work
        DispatchQueue.main.asyncAfter(deadline: .now() + delay, execute: work)
    }

    func runSearch() {
        pendingSearch?.cancel()
        let q = searchQuery.trimmingCharacters(in: .whitespacesAndNewlines)
        // Two characters, as the Android reader asks: one letter matches
        // nearly every verse and is not worth a scan.
        if q.count < 2 {
            searchHits = []
            searchElapsedMs = 0
            isSearching = false
            return
        }
        let filter = (searchCurrentBookOnly && activeBook != nil) ? activeBook?.id : nil
        isSearching = true
        searchQueue.async { [weak self] in
            guard let self else { return }
            let (ms, hits) = self.db.searchCorpus(rawQuery: q, bookIdFilter: filter)
            DispatchQueue.main.async {
                // The field may have moved on while this scan was running.
                guard q == self.searchQuery.trimmingCharacters(in: .whitespacesAndNewlines) else { return }
                self.searchElapsedMs = ms
                self.searchHits = hits
                self.isSearching = false
            }
        }
    }

    func toggleBookmark(for entry: EntryRecord, chapterNumber: Int) {
        guard let book = activeBook else { return }
        let item = BookmarkItem(
            bookId: book.id,
            bookTitleSa: book.titleSa,
            collection: book.collection,
            chapterNumber: chapterNumber,
            entryIndex: entry.entryIndex,
            entryId: entry.entryId,
            heading: entry.heading,
            moolaPreview: String(entry.moola.prefix(80)).replacingOccurrences(of: "\n", with: " ")
        )
        let added = db.toggleBookmark(item)
        bookmarks = db.getBookmarks()
        showToast(added ? t("चिह्नितम्", "Bookmarked") : t("चिह्नं निष्कासितम्", "Bookmark removed"))
    }

    func copyWithCitation(_ entry: EntryRecord) {
        guard let book = activeBook else { return }
        var parts: [String] = []
        if !entry.moola.isEmpty { parts.append(entry.moola) }
        if showBhashya && !entry.bhashya.isEmpty {
            parts.append("॥ \(book.proseLabelSa) ॥\n\(entry.bhashya)")
        }
        let tk = entry.teekas[activeTeekaId] ?? entry.teeka
        let tkName = book.teekaOptions.first(where: { $0.id == activeTeekaId })?.nameSa ?? "टीका"
        if showTeeka && !tk.isEmpty {
            parts.append("॥ \(tkName) ॥\n\(tk)")
        }
        parts.append("— \(book.titleSa) (\(entry.entryId))")

        NSPasteboard.general.clearContents()
        NSPasteboard.general.setString(parts.joined(separator: "\n\n"), forType: .string)
        showToast("प्रतिलिखितम् — \(book.titleSa)")
    }

    func showToast(_ msg: String) {
        toastMsg = msg
        DispatchQueue.main.asyncAfter(deadline: .now() + 2.0) { [weak self] in
            if self?.toastMsg == msg {
                self?.toastMsg = ""
            }
        }
    }

    func prevTourStep() {
        guard let s = tourStep, s > 0 else { return }
        tourStep = s - 1
    }

    func nextTourStep() {
        guard let s = tourStep else { return }
        if s + 1 >= 6 {
            tourStep = nil
            prefs.tourCompleted = true
            savePrefs()
        } else {
            tourStep = s + 1
        }
    }

    func skipTour() {
        tourStep = nil
        prefs.tourCompleted = true
        savePrefs()
    }
}

final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    private var observers: [NSObjectProtocol] = []
    weak var model: AppModel?
    var openNewWindow: (() -> Void)?
    var openUpdatesWindow: (() -> Void)?

    @objc func showUpdatesWindow() {
        NSApp.activate(ignoringOtherApps: true)
        openUpdatesWindow?()
    }

    /// Closing the last window quits. Without this the window went away and the
    /// process stayed in the Dock, so the app had to be forced to quit.
    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool {
        true
    }

    func applicationDidFinishLaunching(_ notification: Notification) {
        NSWindow.allowsAutomaticWindowTabbing = false
        let nc = NotificationCenter.default
        observers.append(
            nc.addObserver(forName: NSMenu.didBeginTrackingNotification, object: nil, queue: .main) { [weak self] _ in
                self?.pruneMainMenu()
                DispatchQueue.main.async { self?.pruneMainMenu() }
            }
        )
        // The app has two window scenes, so AppKit does not report "the last
        // window closed" and the red button left the process running. Close the
        // last window on screen and quit.
        observers.append(
            nc.addObserver(forName: NSWindow.willCloseNotification, object: nil, queue: .main) { _ in
                DispatchQueue.main.async {
                    let left = NSApp.windows.filter { $0.isVisible && $0.level == .normal }
                    if left.isEmpty { NSApp.terminate(nil) }
                }
            }
        )
        observers.append(
            nc.addObserver(forName: .uiLanguageChanged, object: nil, queue: .main) { [weak self] _ in
                guard let self else { return }
                self.builtLanguage = nil
                self.pruneMainMenu()
                self.schedulePrune()
                self.applyWindowTitles()
            }
        )
        observers.append(
            nc.addObserver(forName: NSWindow.didBecomeKeyNotification, object: nil, queue: .main) { [weak self] _ in
                self?.schedulePrune()
            }
        )
        observers.append(
            nc.addObserver(forName: NSWindow.didBecomeMainNotification, object: nil, queue: .main) { [weak self] _ in
                self?.schedulePrune()
            }
        )
        schedulePrune()
        applyWindowTitles()
    }

    func applicationDidBecomeActive(_ notification: Notification) {
        schedulePrune()
    }

    deinit {
        for obs in observers {
            NotificationCenter.default.removeObserver(obs)
        }
    }

    private func schedulePrune() {
        pruneMainMenu()
        applyWindowTitles()
        DispatchQueue.main.async { [weak self] in
            self?.pruneMainMenu()
            self?.applyWindowTitles()
        }
        for delay in [0.1, 0.5, 1.5, 3.0] {
            DispatchQueue.main.asyncAfter(deadline: .now() + delay) { [weak self] in
                self?.pruneMainMenu()
                self?.applyWindowTitles()
            }
        }
    }

    private func applyWindowTitles() {
        let mainTitle = t("अद्वैतग्रन्थाः", "Advaita GranthaaH")
        let updatesTitle = t("अद्यतनानि", "Updates")
        for window in NSApp.windows {
            let title = window.title
            if title == "अद्वैतग्रन्थाः" || title == "Advaita GranthaaH" {
                window.title = mainTitle
            } else if title.contains("अद्यतन") || title == "Updates" {
                window.title = updatesTitle
            }
        }
    }

    private var builtLanguage: UILanguage?

    private func pruneMainMenu() {
        guard let mainMenu = NSApp.mainMenu else { return }
        let lang = L10n.current
        let force = builtLanguage != lang
        builtLanguage = lang

        // Remove unnecessary top-level menus (View, Help, Format, etc.).
        // Keep: App (index 0), File, Edit, Display, Window.
        let keepIdentifiers: Set<String> = [
            "com.apple.menu.application",
            "com.apple.menu.file",
            "com.apple.menu.edit",
            "com.apple.menu.window",
            "ag.app.menu",
            "ag.file.menu",
            "ag.edit.menu",
            "ag.display.menu",
            "ag.window.menu",
            "ag.help.menu"
        ]
        for item in mainMenu.items.reversed() {
            let id = item.identifier?.rawValue ?? ""
            let title = item.title
            if item == mainMenu.items.first { continue }
            if keepIdentifiers.contains(id) { continue }
            if title.hasPrefix("प्रदर्शनम्") || title == "Display" { continue }
            if title == "Help" || title == "सहायता" { continue }
            if ["File", "Edit", "Window", "सञ्चिका", "सम्पादनम्", "गवाक्षः"].contains(title) { continue }
            if title.hasPrefix("सञ्चिका") || title.hasPrefix("सम्पादनम्") || title.hasPrefix("गवाक्षः") { continue }
            mainMenu.removeItem(item)
        }

        // 1. App menu
        if let appItem = mainMenu.items.first {
            appItem.title = t("अद्वैतग्रन्थाः", "Advaita GranthaaH")
            let agAppID = NSUserInterfaceItemIdentifier("ag.app.menu")
            if force || appItem.submenu?.identifier != agAppID {
                appItem.submenu = makeAppMenu()
            }
        }

        // 2. File menu
        let agFileID = NSUserInterfaceItemIdentifier("ag.file.menu")
        let fileItem: NSMenuItem
        if let existingFile = mainMenu.items.first(where: {
            $0.identifier?.rawValue == "com.apple.menu.file" || $0.title == "File" || $0.title.hasPrefix("सञ्चिका")
        }) {
            fileItem = existingFile
        } else {
            fileItem = NSMenuItem(title: t("सञ्चिका", "File"), action: nil, keyEquivalent: "")
            mainMenu.insertItem(fileItem, at: min(1, mainMenu.items.count))
        }
        fileItem.title = t("सञ्चिका", "File")
        if force || fileItem.submenu?.identifier != agFileID {
            fileItem.submenu = makeFileMenu()
        }

        // 3. Edit menu
        if let editItem = mainMenu.items.first(where: {
            $0.identifier?.rawValue == "com.apple.menu.edit" || $0.title == "Edit" || $0.title.hasPrefix("सम्पादनम्")
        }) {
            editItem.title = t("सम्पादनम्", "Edit")
            let agEditID = NSUserInterfaceItemIdentifier("ag.edit.menu")
            if force || editItem.submenu?.identifier != agEditID {
                editItem.submenu = makeEditMenu()
            }
        }

        // 4. Display menu (the SwiftUI command menu is replaced so its items
        // can be single-language too)
        let displayItem: NSMenuItem
        if let existingDisplay = mainMenu.items.first(where: {
            $0.title.hasPrefix("प्रदर्शनम्") || $0.title == "Display"
        }) {
            displayItem = existingDisplay
        } else {
            displayItem = NSMenuItem(title: t("प्रदर्शनम्", "Display"), action: nil, keyEquivalent: "")
            let beforeWindow = mainMenu.items.firstIndex(where: {
                $0.title.hasPrefix("गवाक्षः") || $0.title == "Window"
            }) ?? mainMenu.items.count
            mainMenu.insertItem(displayItem, at: beforeWindow)
        }
        displayItem.title = t("प्रदर्शनम्", "Display")
        let agDisplayID = NSUserInterfaceItemIdentifier("ag.display.menu")
        if force || displayItem.submenu?.identifier != agDisplayID {
            displayItem.submenu = makeDisplayMenu()
        }
        mainMenu.setSubmenu(displayItem.submenu, for: displayItem)

        // 5. Window menu
        if let winItem = mainMenu.items.first(where: {
            $0.identifier?.rawValue == "com.apple.menu.window" || $0.title == "Window" || $0.title.hasPrefix("गवाक्षः")
        }) {
            winItem.title = t("गवाक्षः", "Window")
            let agWinID = NSUserInterfaceItemIdentifier("ag.window.menu")
            if force || winItem.submenu?.identifier != agWinID {
                let cleanWin = makeWindowMenu()
                winItem.submenu = cleanWin
                cleanWin.delegate = self
                NSApp.windowsMenu = cleanWin
            } else {
                winItem.submenu?.delegate = self
            }
        }

        // 6. Help menu (website + public repo)
        let helpItem: NSMenuItem
        if let existingHelp = mainMenu.items.first(where: { $0.title == "Help" || $0.title == "सहायता" }) {
            helpItem = existingHelp
        } else {
            helpItem = NSMenuItem(title: t("सहायता", "Help"), action: nil, keyEquivalent: "")
            mainMenu.addItem(helpItem)
        }
        helpItem.title = t("सहायता", "Help")
        let agHelpID = NSUserInterfaceItemIdentifier("ag.help.menu")
        if force || helpItem.submenu?.identifier != agHelpID {
            helpItem.submenu = makeHelpMenu()
        }
    }

    private func makeHelpMenu() -> NSMenu {
        let menu = NSMenu(title: t("सहायता", "Help"))
        menu.identifier = NSUserInterfaceItemIdentifier("ag.help.menu")

        let website = NSMenuItem(title: t("जालस्थानम्", "Website"),
                                 action: #selector(openWebsite), keyEquivalent: "")
        website.target = self
        let github = NSMenuItem(title: "GitHub", action: #selector(openGitHub), keyEquivalent: "")
        github.target = self

        menu.addItem(website)
        menu.addItem(github)
        return menu
    }

    @objc private func openWebsite() {
        NSWorkspace.shared.open(URL(string: "https://advaita-granthaah.github.io/")!)
    }

    @objc private func openGitHub() {
        NSWorkspace.shared.open(URL(string: "https://github.com/GranthaSangraha/Advaita-GranthaaH")!)
    }

    private func makeAppMenu() -> NSMenu {
        let menu = NSMenu(title: t("अद्वैतग्रन्थाः", "Advaita GranthaaH"))
        menu.identifier = NSUserInterfaceItemIdentifier("ag.app.menu")

        let about = NSMenuItem(title: t("अद्वैतग्रन्थाः विषये", "About Advaita GranthaaH"),
                               action: #selector(NSApplication.orderFrontStandardAboutPanel(_:)), keyEquivalent: "")
        let updates = NSMenuItem(title: t("अद्यतनानि…", "Updates…"), action: #selector(AppDelegate.showUpdatesWindow), keyEquivalent: ",")
        updates.target = self
        let hide = NSMenuItem(title: t("अद्वैतग्रन्थाः गोपयतु", "Hide Advaita GranthaaH"),
                              action: #selector(NSApplication.hide(_:)), keyEquivalent: "h")
        let hideOthers = NSMenuItem(title: t("अन्यानि गोपयतु", "Hide Others"),
                                    action: #selector(NSApplication.hideOtherApplications(_:)), keyEquivalent: "h")
        hideOthers.keyEquivalentModifierMask = [.command, .option]
        let showAll = NSMenuItem(title: t("सर्वाणि दर्शयतु", "Show All"),
                                 action: #selector(NSApplication.unhideAllApplications(_:)), keyEquivalent: "")
        let quit = NSMenuItem(title: t("अद्वैतग्रन्थाः समापयतु", "Quit Advaita GranthaaH"),
                              action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")

        menu.addItem(about)
        menu.addItem(updates)
        menu.addItem(.separator())
        menu.addItem(hide)
        menu.addItem(hideOthers)
        menu.addItem(showAll)
        menu.addItem(.separator())
        menu.addItem(quit)
        return menu
    }

    private func makeFileMenu() -> NSMenu {
        let menu = NSMenu(title: t("सञ्चिका", "File"))
        menu.identifier = NSUserInterfaceItemIdentifier("ag.file.menu")

        let newWin = NSMenuItem(title: t("नूतनसन्दर्भगवाक्षः", "New Window"),
                                action: #selector(openNewWindowMenu(_:)), keyEquivalent: "n")
        newWin.target = self
        let close = NSMenuItem(title: t("गवाक्षं पिदधातु", "Close Window"),
                               action: #selector(NSWindow.performClose(_:)), keyEquivalent: "w")

        menu.addItem(newWin)
        menu.addItem(close)
        return menu
    }

    private func makeEditMenu() -> NSMenu {
        let menu = NSMenu(title: t("सम्पादनम्", "Edit"))
        menu.identifier = NSUserInterfaceItemIdentifier("ag.edit.menu")

        let cut = NSMenuItem(title: t("कर्तयतु", "Cut"), action: #selector(NSText.cut(_:)), keyEquivalent: "x")
        let copy = NSMenuItem(title: t("प्रतिलिपिः", "Copy"), action: #selector(NSText.copy(_:)), keyEquivalent: "c")
        let paste = NSMenuItem(title: t("आरोपयतु", "Paste"), action: #selector(NSText.paste(_:)), keyEquivalent: "v")
        let delete = NSMenuItem(title: t("मार्जयतु", "Delete"), action: #selector(NSText.delete(_:)), keyEquivalent: "")
        let selectAll = NSMenuItem(title: t("सर्वं चिनुतु", "Select All"), action: #selector(NSText.selectAll(_:)), keyEquivalent: "a")
        let find = NSMenuItem(title: t("अन्वेषणम्", "Find"), action: #selector(openSearchMenu(_:)), keyEquivalent: "f")
        find.target = self

        menu.addItem(cut)
        menu.addItem(copy)
        menu.addItem(paste)
        menu.addItem(delete)
        menu.addItem(selectAll)
        menu.addItem(.separator())
        menu.addItem(find)
        return menu
    }

    private func makeDisplayMenu() -> NSMenu {
        let menu = NSMenu(title: t("प्रदर्शनम्", "Display"))
        menu.identifier = NSUserInterfaceItemIdentifier("ag.display.menu")
        let currentTheme = model?.prefs.themeMode ?? "system"

        let themes: [(String, Selector, String, String)] = [
            (t("स्वतः", "System"), #selector(menuThemeSystem), "system", ""),
            (t("पत्रम्", "Sepia"), #selector(menuThemeSepia), "sepia", "1"),
            (t("शुक्लम्", "Light"), #selector(menuThemeLight), "light", "2"),
            (t("रात्रिः", "Dark"), #selector(menuThemeDark), "dark", "3"),
        ]
        for (title, action, mode, key) in themes {
            let item = NSMenuItem(title: title, action: action, keyEquivalent: key)
            item.target = self
            item.representedObject = mode
            item.state = currentTheme == mode ? .on : .off
            menu.addItem(item)
        }

        menu.addItem(.separator())
        let bigger = NSMenuItem(title: t("अक्षरवृद्धिः", "Increase Text Size"), action: #selector(menuFontBigger), keyEquivalent: "=")
        let smaller = NSMenuItem(title: t("अक्षरह्रासः", "Decrease Text Size"), action: #selector(menuFontSmaller), keyEquivalent: "-")
        bigger.target = self
        smaller.target = self
        menu.addItem(bigger)
        menu.addItem(smaller)

        menu.addItem(.separator())
        let languageItem = NSMenuItem(title: t("भाषा", "Language"), action: nil, keyEquivalent: "")
        let languageMenu = NSMenu(title: t("भाषा", "Language"))
        languageMenu.identifier = NSUserInterfaceItemIdentifier("ag.display.language")
        let sa = NSMenuItem(title: UILanguage.sa.label, action: #selector(menuLanguageSanskrit), keyEquivalent: "")
        sa.target = self
        sa.representedObject = "sa"
        sa.state = L10n.current == .sa ? .on : .off
        let en = NSMenuItem(title: UILanguage.en.label, action: #selector(menuLanguageEnglish), keyEquivalent: "")
        en.target = self
        en.representedObject = "en"
        en.state = L10n.current == .en ? .on : .off
        languageMenu.addItem(sa)
        languageMenu.addItem(en)
        languageItem.submenu = languageMenu
        menu.addItem(languageItem)

        menu.delegate = self
        return menu
    }

    @objc private func menuLanguageSanskrit() { model?.setLanguage(.sa) }
    @objc private func menuLanguageEnglish() { model?.setLanguage(.en) }

    private func makeWindowMenu() -> NSMenu {
        let menu = NSMenu(title: t("गवाक्षः", "Window"))
        menu.identifier = NSUserInterfaceItemIdentifier("ag.window.menu")

        let minimize = NSMenuItem(title: t("न्यूनतमम्", "Minimize"),
                                  action: #selector(NSWindow.performMiniaturize(_:)), keyEquivalent: "m")
        let zoom = NSMenuItem(title: t("विस्तारः", "Zoom"),
                              action: #selector(NSWindow.performZoom(_:)), keyEquivalent: "")
        let full = NSMenuItem(title: t("पूर्णपटलम्", "Enter Full Screen"),
                              action: #selector(toggleKeyWindowFullScreen(_:)), keyEquivalent: "f")
        full.target = self
        full.keyEquivalentModifierMask = [.command, .control]
        let front = NSMenuItem(title: t("सर्वाणि पुरतः", "Bring All to Front"),
                               action: #selector(NSApplication.arrangeInFront(_:)), keyEquivalent: "")

        menu.addItem(minimize)
        menu.addItem(zoom)
        menu.addItem(full)
        menu.addItem(.separator())
        menu.addItem(front)
        return menu
    }

    @objc private func menuThemeSystem() { setTheme("system") }
    @objc private func menuThemeSepia() { setTheme("sepia") }
    @objc private func menuThemeLight() { setTheme("light") }
    @objc private func menuThemeDark() { setTheme("dark") }

    private func setTheme(_ mode: String) {
        model?.prefs.themeMode = mode
        model?.savePrefs()
    }

    @objc private func menuFontBigger() {
        guard let model else { return }
        model.prefs.fontSize = min(30, model.prefs.fontSize + 1)
        model.savePrefs()
    }

    @objc private func menuFontSmaller() {
        guard let model else { return }
        model.prefs.fontSize = max(14, model.prefs.fontSize - 1)
        model.savePrefs()
    }

    @objc private func openNewWindowMenu(_ sender: Any?) {
        openNewWindow?()
    }

    @objc private func openSearchMenu(_ sender: Any?) {
        model?.openSearch()
    }

    @objc private func toggleKeyWindowFullScreen(_ sender: Any?) {
        NSApp.keyWindow?.toggleFullScreen(nil)
    }

    func menuWillOpen(_ menu: NSMenu) {
        let menuID = menu.identifier?.rawValue ?? ""

        if menuID == "ag.display.menu" || menuID == "ag.display.language" {
            let theme = model?.prefs.themeMode ?? "system"
            for item in menu.items {
                if let mode = item.representedObject as? String, menuID == "ag.display.menu" {
                    item.state = theme == mode ? .on : .off
                }
                if let code = item.representedObject as? String, menuID == "ag.display.language" {
                    item.state = code == L10n.current.rawValue ? .on : .off
                }
                if let sub = item.submenu, sub.identifier?.rawValue == "ag.display.language" {
                    for langItem in sub.items {
                        if let code = langItem.representedObject as? String {
                            langItem.state = code == L10n.current.rawValue ? .on : .off
                        }
                    }
                }
            }
            return
        }

        guard menuID == "ag.window.menu" else { return }
        let isFullScreen = NSApp.keyWindow?.styleMask.contains(.fullScreen) == true
        for item in menu.items.reversed() {
            if item.isSeparatorItem { continue }
            if item.submenu != nil {
                menu.removeItem(item)
                continue
            }
            let title = item.title
            let action = item.action
            if action == #selector(NSWindow.performMiniaturize(_:)) || title.hasPrefix("न्यूनतमम्") || title == "Minimize" {
                item.title = t("न्यूनतमम्", "Minimize")
            } else if action == #selector(NSWindow.performZoom(_:)) || title.hasPrefix("विस्तारः") || title == "Zoom" {
                item.title = t("विस्तारः", "Zoom")
            } else if action == #selector(toggleKeyWindowFullScreen(_:)) {
                item.title = isFullScreen ? t("पूर्णपटलात् बहिः", "Exit Full Screen") : t("पूर्णपटलम्", "Enter Full Screen")
            } else if action == #selector(NSWindow.toggleFullScreen(_:)) || title.contains("Full Screen") {
                menu.removeItem(item)
            } else if action == #selector(NSApplication.arrangeInFront(_:)) || title.hasPrefix("सर्वाणि पुरतः") || title == "Bring All to Front" {
                item.title = t("सर्वाणि पुरतः", "Bring All to Front")
            } else if title == "Fill" || title == "Center" || title == "Remove Window from Set" || title.hasPrefix("Move ") || title.hasPrefix("Tile ") {
                menu.removeItem(item)
            } else if action == NSSelectorFromString("makeKeyAndOrderFront:") || (action == nil && item.target == nil) {
                continue
            } else if action != nil && title != "अद्वैतग्रन्थाः" && title != "Advaita GranthaaH" {
                menu.removeItem(item)
            }
        }
        collapseSeparators(in: menu)
    }

    private func collapseSeparators(in menu: NSMenu) {
        var prevWasSep = true
        for item in menu.items {
            if item.isSeparatorItem {
                if prevWasSep {
                    menu.removeItem(item)
                } else {
                    prevWasSep = true
                }
            } else {
                prevWasSep = false
            }
        }
        if let last = menu.items.last, last.isSeparatorItem {
            menu.removeItem(last)
        }
    }
}

private struct PrunedAppMenuCommands: Commands {
    var body: some Commands {
        CommandGroup(replacing: .appTermination) {
            Button(t("पिदधातु", "Quit")) { NSApp.terminate(nil) }
                .keyboardShortcut("q")
        }
        CommandGroup(replacing: .appSettings) {}
        CommandGroup(replacing: .systemServices) {}
        CommandGroup(replacing: .saveItem) {}
        CommandGroup(replacing: .importExport) {}
        CommandGroup(replacing: .printItem) {}
    }
}

private struct PrunedEditViewHelpCommands: Commands {
    var body: some Commands {
        CommandGroup(replacing: .undoRedo) {}
        CommandGroup(replacing: .textFormatting) {}
        CommandGroup(replacing: .toolbar) {}
        CommandGroup(replacing: .sidebar) {}
        CommandGroup(replacing: .help) {}
    }
}

@main
struct AdvaitaGranthaaHApp: App {
    @NSApplicationDelegateAdaptor(AppDelegate.self) private var appDelegate
    // Keep as a plain reference (not @StateObject) so App.body/.commands never
    // re-evaluate and flash/rebuild NSApp.mainMenu on reading-state updates.
    private let model = AppModel()
    @StateObject private var updateManager = UpdateManager()
    @Environment(\.openWindow) private var openWindow

    var body: some Scene {
        WindowGroup(t("अद्वैतग्रन्थाः", "Advaita GranthaaH"), id: "main") {
            RootView()
                .environmentObject(model)
                .frame(minWidth: 940, minHeight: 640)
                .onAppear {
                    appDelegate.model = model
                    appDelegate.openNewWindow = { openWindow(id: "main") }
                    appDelegate.openUpdatesWindow = { openWindow(id: "updates") }
                    updateManager.autoCheckIfDue()
                }
        }
        .defaultSize(width: 1320, height: 860)
        .commands {
            PrunedAppMenuCommands()
            PrunedEditViewHelpCommands()
            CommandGroup(replacing: .newItem) {
                Button(t("नूतनसन्दर्भगवाक्षः", "New Window")) {
                    openWindow(id: "main")
                }
                .keyboardShortcut("n", modifiers: .command)
            }
            CommandGroup(after: .textEditing) {
                Button(t("अन्वेषणम्", "Find")) {
                    model.openSearch()
                }
                .keyboardShortcut("f", modifiers: .command)
            }
            CommandMenu(t("प्रदर्शनम्", "Display")) {
                Button(t("स्वतः", "System")) { model.prefs.themeMode = "system"; model.savePrefs() }
                Button(t("पत्रम्", "Sepia")) { model.prefs.themeMode = "sepia"; model.savePrefs() }
                    .keyboardShortcut("1", modifiers: .command)
                Button(t("शुक्लम्", "Light")) { model.prefs.themeMode = "light"; model.savePrefs() }
                    .keyboardShortcut("2", modifiers: .command)
                Button(t("रात्रिः", "Dark")) { model.prefs.themeMode = "dark"; model.savePrefs() }
                    .keyboardShortcut("3", modifiers: .command)
                Divider()
                Button(t("अक्षरवृद्धिः", "Increase Text Size")) {
                    model.prefs.fontSize = min(30, model.prefs.fontSize + 1)
                    model.savePrefs()
                }
                .keyboardShortcut("=", modifiers: .command)
                Button(t("अक्षरह्रासः", "Decrease Text Size")) {
                    model.prefs.fontSize = max(14, model.prefs.fontSize - 1)
                    model.savePrefs()
                }
                .keyboardShortcut("-", modifiers: .command)
            }
        }
        Window(t("अद्यतनानि", "Updates"), id: "updates") {
            UpdateSettingsPane(
                updates: updateManager,
                mode: model.prefs.themeMode,
                warmth: model.prefs.sepiaWarmth
            )
            .environmentObject(model)
        }
        .windowResizability(.contentSize)
        .defaultPosition(.center)
    }
}
