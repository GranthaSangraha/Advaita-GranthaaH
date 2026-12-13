import SwiftUI
import AppKit

/// One verse of the grantha in reading order: its entry with the chapter it
/// belongs to, loaded once when the grantha opens so the reader can scroll
/// across chapter boundaries without reloading a chapter at a time.
struct FlatEntry: Equatable {
    let chapterNumber: Int
    let entry: EntryRecord
}

/// Which text of a verse a row carries.
enum RowLayer: Equatable {
    case moola
    case bhashya
    case teeka
}

/// One column of a row: a piece of one text of a verse, where it sits in that
/// text, and whether it opens a paragraph — so its first piece carries the
/// box's top corners, its last the bottom ones, and a paragraph break still
/// reads as one.
struct RowCell: Equatable {
    let layer: RowLayer
    let text: String
    let piece: Int
    let pieces: Int
    let newParagraph: Bool
}

/// One piece of a text of a verse, and whether it opens a paragraph.
struct RowPiece {
    let text: String
    let opensParagraph: Bool
}

/// One row of the reader: a piece of one verse's card — its mūla, a piece of
/// its bhāṣya or ṭīkā, or a piece of each side by side.
///
/// The list is one row per piece rather than one row per verse, so both a
/// verse and a word found in a long ṭīkā are a row the list *opens at*. That
/// is what a grantha opened at its saved place needs: a jump made after the
/// page exists reaches the verse two or three seconds late on macOS, while a
/// row the list starts at is simply where the page begins.
struct FlatRow: Equatable {
    let chapterNumber: Int
    let entry: EntryRecord
    /// Where the verse sits among the grantha's verses, and how many there
    /// are, for the card's percentage — the same number the library and the
    /// other two apps show.
    let verseIndex: Int
    let verseCount: Int
    /// The columns of this row, in the order the card draws them.
    let cells: [RowCell]
    /// Which row this is of its verse's rows, and how many the verse has, so
    /// the first carries the card's top corners and the last the bottom ones.
    let piece: Int
    let pieces: Int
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
    /// The rows the reader draws: one per piece of every verse, so a verse and
    /// a word found in a long ṭīkā are both a row the list opens at.
    @Published var flatRows: [FlatRow] = []
    /// The row the list opens at — a position it starts at, given once when a
    /// grantha opens and cleared once the page is there. It is the one thing a
    /// jump after the page exists cannot do in time: a position reaches its
    /// row, a jump made after the page exists lands two or three seconds late
    /// on macOS (the handover measured it).
    @Published private(set) var openRow: Int?
    /// The row the reader asked to show: a jump after the page exists, made
    /// with the reader's own `scrollTo`, which estimates the rows behind the
    /// page instead of measuring them.
    @Published private(set) var jumpRow: Int?
    /// Bumped with every jump, so asking for the row the page already shows
    /// moves it again (a value that does not change is not a change).
    @Published private(set) var jumpToken: Int = 0
    @Published var activeEntryIndex: Int = 0

    /// The row the page is opening or jumping to. The first report after it is
    /// the page arriving there — not the reader scrolling — so it never moves
    /// the record. Every report after it is the reader, and does.
    private var openingRow: Int?
    /// The row the follow last reported at the top of the page, so a rebuild
    /// of the rows keeps the verse being read where it is, and the footer steps
    /// from there.
    private var visibleRow: Int?

    /// The verse being read — the one at the top of the page — so the footer
    /// can step to the verse before it or after it.
    var readingVerseIndex: Int? {
        guard let row = visibleRow, row >= 0, row < flatRows.count else { return nil }
        return flatRows[row].verseIndex
    }

    /// The grantha's verses in reading order, loaded once at open, so a layer
    /// or ṭīkā change rebuilds the rows without going back to the database.
    private var verses: [FlatEntry] = []
    /// The first row of each verse, and the verse of the neighbouring
    /// adhikaraṇa, so the card's arrows and the search resolve a verse in
    /// constant time rather than searching the rows.
    private var firstRowOfVerse: [Int] = []
    private var prevAdhikaranaVerse: [Int?] = []
    private var nextAdhikaranaVerse: [Int?] = []
    /// True while a grantha is being opened: the layers and the ṭīkā that
    /// `openBook` sets must not rebuild the rows before its verses exist.
    private var isOpening = false

    @Published var showToc: Bool = true
    /// How wide the contents pane is, dragged by the rule between it and the
    /// page: a reader sets it once and it stays for the session.
    @Published var paneWidth: Double = 280
    /// The width the pane had when the rule was taken hold of, so a drag moves
    /// it from there rather than from what the drag itself has made of it.
    var paneDragStart: Double?
    @Published var sideBySide: Bool = true { didSet { rebuildRowsIfOpen() } }
    @Published var showMoola: Bool = true { didSet { rebuildRowsIfOpen() } }
    @Published var showBhashya: Bool = true { didSet { rebuildRowsIfOpen() } }
    @Published var showTeeka: Bool = true { didSet { rebuildRowsIfOpen() } }
    @Published var activeTeekaId: String = "" {
        didSet { if oldValue != activeTeekaId { rebuildRowsIfOpen() } }
    }

    @Published var showAaPanel: Bool = false
    @Published var showSearchSheet: Bool = false

    /// A search can be minimized to a small floating bar, which stays open
    /// while the page is used, and comes back on a click.
    @Published var searchMinimized: Bool = false

    /// Where the reader has dragged the minimized search.
    @Published var searchBarPosition: CGSize = .zero
    @Published var searchBarDragging: CGSize = .zero

    /// Opening the search from anywhere brings it back, even if it was
    /// minimized, so the icon in the bar always shows the answer — searched
    /// again if its hits were released when the answer was closed.
    func openSearch() {
        searchMinimized = false
        showSearchSheet = true
        if searchHits.isEmpty, !isSearching,
           searchQuery.trimmingCharacters(in: .whitespacesAndNewlines).count >= 2 {
            runSearch()
        }
    }

    /// Close the search and release its answer.
    ///
    /// The hits are one per occurrence, not one per verse: two letters can sit
    /// in hundreds of thousands of places across the forty granthas, and the
    /// answer is not needed once it is closed. The query stays — the words it
    /// marked in the page stay marked — and opening the search again searches
    /// the same words again, which is what the reader sees.
    func closeSearch() {
        showSearchSheet = false
        searchMinimized = false
        searchHits = []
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

    /// Keeps the contents pane within a width the page still has room beside:
    /// narrower than its boxes cannot be read, wider than this leaves two or
    /// three words a line on a small screen.
    func setPaneWidth(_ width: Double) {
        paneWidth = min(max(width, 200), 560)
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
    /// two results on the same word in one verse open on their own pieces.
    ///
    /// A grantha opened over another starts its page's list at the row. A
    /// place in the list already on the page is a jump — and a jump after a
    /// page exists is not what a grantha opened at its place needs: it reaches
    /// its verse two or three seconds late on macOS (the handover measured
    /// it), while a list that opens at a row is there from its first layout.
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
        isOpening = true
        defer { isOpening = false }
        // A grantha opened over another is a new page's list, which starts at
        // its row; the one already on the page is a jump.
        let freshPage = activeBook?.id != bookId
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

        // Load every chapter's entries once into one continuous list so the
        // reader can scroll across chapter boundaries without reloading.
        var flat: [FlatEntry] = []
        for ch in chapters {
            for entry in db.getChapterEntries(bookId: bookId, chapterNumber: ch.number) {
                flat.append(FlatEntry(chapterNumber: ch.number, entry: entry))
            }
        }
        verses = flat
        indexAdhikaranas()
        flatRows = buildRows()
        firstRowOfVerse = firstRowsByVerse()

        // The verse is what the library's card names: without it the reader
        // would open the grantha at its first verse, whatever the bar said.
        var targetChap = chapter ?? chapters.first?.number ?? 1
        var targetEntry = entryIndex
        var targetId: String?
        if let entryId, let at = verses.firstIndex(where: { $0.entry.entryId == entryId }) {
            targetChap = verses[at].chapterNumber
            targetEntry = verses[at].entry.entryIndex
            targetId = entryId
        }
        let verseIndex = verses.firstIndex {
            if let targetId { return $0.entry.entryId == targetId }
            return $0.chapterNumber == targetChap && $0.entry.entryIndex == targetEntry
        } ?? 0
        refreshSidebar(
            chapterNumber: verses[verseIndex].chapterNumber,
            entryIndex: verses[verseIndex].entry.entryIndex,
            padaHint: nil
        )
        activeEntryIndex = verses[verseIndex].entry.entryIndex

        // The row the page opens at: the piece a search hit was found in, or
        // the verse's first row. A word inside a long ṭīkā is exact with no
        // scroll at all, because the word's own piece is a row.
        var row = firstRowOfVerse[verseIndex]
        if let layer, let found = searchedRow(verse: verseIndex, layer: layer, matchIndex: matchIndex) {
            row = found
        }
        openingRow = row
        visibleRow = row
        if freshPage {
            // A new page's list starts at the row: a position, not a jump.
            openRow = row
        } else {
            // The same list, another place: the page exists, so it is shown.
            jump(to: row)
        }
        saveReadingState(row: flatRows[row])
    }

    /// The row holding the words of a search hit: the piece of the layer the
    /// `matchIndex`-th occurrence sits in, as the search counted it.
    private func searchedRow(verse verseIndex: Int, layer: String, matchIndex: Int) -> Int? {
        let query = searchQuery.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !query.isEmpty else { return nil }
        let entry = verses[verseIndex].entry
        let rowLayer: RowLayer
        let text: String
        switch layer {
        case "Bhashya":
            rowLayer = .bhashya
            text = entry.bhashya
        case "Teeka":
            rowLayer = .teeka
            text = entry.teekas[activeTeekaId] ?? entry.teeka
        default:
            rowLayer = .moola
            text = entry.moola
        }
        guard !text.isEmpty,
              let found = DevaChunks.piece(holding: matchIndex, of: query, in: text)
        else { return nil }
        return row(ofVerse: verseIndex, layer: rowLayer, piece: found.index)
    }

    /// The first row of a verse — the row its card begins at.
    func firstRow(ofVerse verseIndex: Int) -> Int? {
        guard verseIndex >= 0, verseIndex < firstRowOfVerse.count else { return nil }
        return firstRowOfVerse[verseIndex]
    }

    /// The row of one piece of a verse, when that piece is drawn.
    private func row(ofVerse verseIndex: Int, layer: RowLayer, piece: Int) -> Int? {
        guard let start = firstRow(ofVerse: verseIndex) else { return nil }
        var i = start
        while i < flatRows.count, flatRows[i].verseIndex == verseIndex {
            if flatRows[i].cells.contains(where: { $0.layer == layer && $0.piece == piece }) {
                return i
            }
            i += 1
        }
        return nil
    }

    /// The first row of every verse: the rows are contiguous per verse, so
    /// this is one pass over them.
    private func firstRowsByVerse() -> [Int] {
        var first = Array(repeating: 0, count: verses.count)
        for (rowIndex, row) in flatRows.enumerated() where row.piece == 0 {
            first[row.verseIndex] = rowIndex
        }
        return first
    }

    /// The runs of one adhikaraṇa, and for each verse the neighbouring run's
    /// first verse, so the card's ↑ ↓ arrows cost nothing while scrolling.
    private func indexAdhikaranas() {
        let n = verses.count
        prevAdhikaranaVerse = Array(repeating: nil, count: n)
        nextAdhikaranaVerse = Array(repeating: nil, count: n)
        guard n > 0 else { return }

        var runs: [(name: String, start: Int)] = []
        for i in 0..<n where i == 0 || verses[i].entry.adhikarana != verses[i - 1].entry.adhikarana {
            runs.append((verses[i].entry.adhikarana, i))
        }
        for r in 0..<runs.count where !runs[r].name.isEmpty {
            var prev: Int?
            var j = r - 1
            while j >= 0 {
                if !runs[j].name.isEmpty && runs[j].name != runs[r].name {
                    prev = runs[j].start
                    break
                }
                j -= 1
            }
            var next: Int?
            var k = r + 1
            while k < runs.count {
                if !runs[k].name.isEmpty && runs[k].name != runs[r].name {
                    next = runs[k].start
                    break
                }
                k += 1
            }
            let end = (r + 1 < runs.count) ? runs[r + 1].start : n
            for i in runs[r].start..<end {
                prevAdhikaranaVerse[i] = prev
                nextAdhikaranaVerse[i] = next
            }
        }
    }

    /// The rows the reader draws: one per piece of every verse, from the
    /// layers that are shown, so a verse's card is drawn as its pieces are —
    /// its first row carries the card's top, its last the bottom.
    private func buildRows() -> [FlatRow] {
        var rows: [FlatRow] = []
        let count = verses.count
        for (verseIndex, verse) in verses.enumerated() {
            let entry = verse.entry
            let moola = shownPieces(showMoola, entry.moola)
            let bhashya = shownPieces(showBhashya, entry.bhashya)
            let teekaText = entry.teekas[activeTeekaId] ?? entry.teeka
            let teeka = shownPieces(showTeeka, teekaText)

            var columns: [[RowCell]] = []
            columns += moola.enumerated().map { piece, cut in
                [RowCell(layer: .moola, text: cut.text, piece: piece, pieces: moola.count,
                         newParagraph: cut.opensParagraph)]
            }
            if sideBySide && !bhashya.isEmpty && !teeka.isEmpty {
                // The bhāṣya and the ṭīkā stay side by side: one row per
                // piece of whichever of the two runs on longer.
                for piece in 0..<max(bhashya.count, teeka.count) {
                    var cells: [RowCell] = []
                    if piece < bhashya.count {
                        let cut = bhashya[piece]
                        cells.append(RowCell(layer: .bhashya, text: cut.text, piece: piece,
                                             pieces: bhashya.count, newParagraph: cut.opensParagraph))
                    }
                    if piece < teeka.count {
                        let cut = teeka[piece]
                        cells.append(RowCell(layer: .teeka, text: cut.text, piece: piece,
                                             pieces: teeka.count, newParagraph: cut.opensParagraph))
                    }
                    columns.append(cells)
                }
            } else {
                columns += bhashya.enumerated().map { piece, cut in
                    [RowCell(layer: .bhashya, text: cut.text, piece: piece, pieces: bhashya.count,
                             newParagraph: cut.opensParagraph)]
                }
                columns += teeka.enumerated().map { piece, cut in
                    [RowCell(layer: .teeka, text: cut.text, piece: piece, pieces: teeka.count,
                             newParagraph: cut.opensParagraph)]
                }
            }
            // A verse with nothing shown keeps its card, so the header, the
            // bookmark and the arrows still stand where the verse is.
            if columns.isEmpty { columns = [[]] }

            let pieces = columns.count
            for (piece, cells) in columns.enumerated() {
                rows.append(FlatRow(
                    chapterNumber: verse.chapterNumber,
                    entry: entry,
                    verseIndex: verseIndex,
                    verseCount: count,
                    cells: cells,
                    piece: piece,
                    pieces: pieces
                ))
            }
        }
        return rows
    }

    /// The pieces of one text of a verse, when that text is shown, each with
    /// whether it opens a paragraph of the text.
    private func shownPieces(_ shown: Bool, _ text: String) -> [RowPiece] {
        guard shown, !text.isEmpty else { return [] }
        var previous: Int?
        return DevaChunks.split(text).map { cut in
            let opens = previous != nil && previous != cut.paragraph
            previous = cut.paragraph
            return RowPiece(text: cut.text, opensParagraph: opens)
        }
    }

    /// Rebuild the rows when a layer or the ṭīkā changes, keeping the verse
    /// that was at the top of the page at the top of the page.
    private func rebuildRowsIfOpen() {
        guard !isOpening, activeBook != nil, !verses.isEmpty else { return }
        rebuildRows()
    }

    private func rebuildRows() {
        let anchored = visibleRow.flatMap { $0 < flatRows.count ? flatRows[$0].verseIndex : nil }
        flatRows = buildRows()
        firstRowOfVerse = firstRowsByVerse()
        if let anchored, let start = firstRow(ofVerse: anchored) {
            jump(to: start)
        }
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

    /// Flat index of a chapter-local (chapter, entryIndex) position: the row
    /// its card begins at, which is what a toc item opens.
    func rowOfEntry(chapterNumber: Int, entryIndex: Int) -> Int? {
        guard let verseIndex = verses.firstIndex(where: {
            $0.chapterNumber == chapterNumber && $0.entry.entryIndex == entryIndex
        }) else { return nil }
        return firstRow(ofVerse: verseIndex)
    }

    private func firstRowOfChapter(_ chapterNumber: Int) -> Int? {
        guard let verseIndex = verses.firstIndex(where: { $0.chapterNumber == chapterNumber }) else { return nil }
        return firstRow(ofVerse: verseIndex)
    }

    /// Write the place reading has reached, from the row at the top of the
    /// page: the verse it belongs to, with the grantha's own unit line, the
    /// library's percentage and the verse the card opens.
    private func saveReadingState(row: FlatRow) {
        guard let book = activeBook else { return }
        let chapter = row.chapterNumber
        let entryIndex = row.entry.entryIndex
        let rs = ReadingState(bookId: book.id, chapterNumber: chapter, entryIndex: entryIndex)
        if readingState != rs {
            db.saveReadingState(rs)
            readingState = rs
        }
        // How far the book has been read: the verse's place among its verses.
        // A verse is one entry, so its ordinal is the fraction read.
        let percent = max(1, min(100, ((row.verseIndex + 1) * 100) / max(1, row.verseCount)))
        // Where it stopped, in the grantha's own units and short enough
        // for one line: १ अ. · १ ब्र. · २ मं.
        let heading = PositionLabel.sa(
            chapterNumber: chapter,
            chapterUnit: SanskritFormat.divisionTerms(bookId: book.id, collection: book.collection).0,
            heading: row.entry.heading
        )
        let known = bookProgress[book.id]
        if known?.percent != percent || known?.heading != heading {
            db.saveBookProgress(
                book.id,
                chapter: chapter,
                percent: percent,
                heading: heading,
                entryId: row.entry.entryId
            )
            bookProgress[book.id] = BookProgress(
                chapter: chapter,
                percent: percent,
                heading: heading,
                entryId: row.entry.entryId
            )
        }
    }

    /// Called by the reader as the page moves. The row at the top of the page
    /// names the verse being read: the sidebar follows it and the place is
    /// written — this never schedules a scroll of its own.
    ///
    /// The first report after an open is the page arriving at the row it was
    /// opened at (or, at the very end of a grantha, the last row it can show).
    /// The record is already at the open's verse, so that report is not the
    /// reader and never moves it; every report after it is, and does.
    func noteTopRow(_ rowIndex: Int) {
        guard rowIndex >= 0, rowIndex < flatRows.count else { return }
        visibleRow = rowIndex
        if openingRow != nil {
            openingRow = nil
            // The page is where it was opened: the position has done its work
            // and is cleared, so nothing drags the page back to it later.
            openRow = nil
            return
        }
        let row = flatRows[rowIndex]
        if row.chapterNumber != activeChapterNum {
            activeEntryIndex = row.entry.entryIndex
            refreshSidebar(chapterNumber: row.chapterNumber, entryIndex: row.entry.entryIndex, padaHint: row.entry.subSection)
        } else if activeEntryIndex != row.entry.entryIndex {
            activeEntryIndex = row.entry.entryIndex
            if !row.entry.subSection.isEmpty, activePada != row.entry.subSection {
                activePada = row.entry.subSection
            }
        }
        saveReadingState(row: row)
    }

    /// Show the row at `rowIndex` — every sidebar, arrow, toc and search jump
    /// ends here.
    func selectRow(_ rowIndex: Int) {
        guard rowIndex >= 0, rowIndex < flatRows.count else { return }
        let row = flatRows[rowIndex]
        activeEntryIndex = row.entry.entryIndex
        if row.chapterNumber != activeChapterNum {
            refreshSidebar(chapterNumber: row.chapterNumber, entryIndex: row.entry.entryIndex, padaHint: row.entry.subSection)
        } else if !row.entry.subSection.isEmpty {
            activePada = row.entry.subSection
        }
        jump(to: rowIndex)
        saveReadingState(row: row)
    }

    /// Jump the page to a row, once it exists. The reader estimates the rows
    /// behind the page instead of measuring them, and the count makes the same
    /// row a change again.
    ///
    /// The position a new page's list opens at is cleared: a jump takes over
    /// from it, so nothing drags the page back to the verse it opened at.
    private func jump(to rowIndex: Int) {
        guard rowIndex >= 0, rowIndex < flatRows.count else { return }
        openingRow = rowIndex
        visibleRow = rowIndex
        openRow = nil
        jumpRow = rowIndex
        jumpToken += 1
    }

    func selectChapter(_ chapterNumber: Int) {
        guard let idx = firstRowOfChapter(chapterNumber) else { return }
        selectRow(idx)
    }

    func selectPada(_ pada: String) {
        activePada = pada
        if let first = toc.first(where: { $0.subSection == pada }),
           let idx = rowOfEntry(chapterNumber: activeChapterNum, entryIndex: first.entryIndex) {
            selectRow(idx)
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

    func hasPrevEntry(verse: Int) -> Bool {
        verse > 0
    }

    func jumpToPrevEntry(verse: Int) {
        if let idx = firstRow(ofVerse: verse - 1) {
            selectRow(idx)
        }
    }

    func prevAdhikaranaRow(verse: Int) -> Int? {
        guard verse >= 0, verse < prevAdhikaranaVerse.count,
              let target = prevAdhikaranaVerse[verse] else { return nil }
        return firstRow(ofVerse: target)
    }

    func hasPrevAdhikarana(verse: Int) -> Bool {
        prevAdhikaranaRow(verse: verse) != nil
    }

    func jumpToPrevAdhikarana(verse: Int) {
        if let idx = prevAdhikaranaRow(verse: verse) {
            selectRow(idx)
        }
    }

    func hasNextEntry(verse: Int) -> Bool {
        verse + 1 < verses.count
    }

    func jumpToNextEntry(verse: Int) {
        if let idx = firstRow(ofVerse: verse + 1) {
            selectRow(idx)
        }
    }

    func nextAdhikaranaRow(verse: Int) -> Int? {
        guard verse >= 0, verse < nextAdhikaranaVerse.count,
              let target = nextAdhikaranaVerse[verse] else { return nil }
        return firstRow(ofVerse: target)
    }

    func hasNextAdhikarana(verse: Int) -> Bool {
        nextAdhikaranaRow(verse: verse) != nil
    }

    func jumpToNextAdhikarana(verse: Int) {
        if let idx = nextAdhikaranaRow(verse: verse) {
            selectRow(idx)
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
        flatRows = []
        verses = []
        firstRowOfVerse = []
        prevAdhikaranaVerse = []
        nextAdhikaranaVerse = []
        openRow = nil
        jumpRow = nil
        openingRow = nil
        visibleRow = nil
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
