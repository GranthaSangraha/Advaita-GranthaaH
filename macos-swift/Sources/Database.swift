import Foundation
import SQLite3

private let SQLITE_TRANSIENT = unsafeBitCast(-1, to: sqlite3_destructor_type.self)

struct TeekaOption: Identifiable, Hashable {
    let id: String
    let nameSa: String
}

struct BookSummary: Identifiable, Hashable {
    let id: String
    let collection: String
    let titleSa: String
    let titleEn: String
    let authorSa: String
    let proseLabelSa: String
    let teekaOptions: [TeekaOption]
    let chapterCount: Int
}

struct ChapterSummary: Identifiable, Hashable {
    var id: Int { number }
    let number: Int
    let titleSa: String
}

struct TocItem: Identifiable, Hashable {
    var id: Int { entryIndex }
    let entryIndex: Int
    let entryId: String
    let heading: String
    let subSection: String
    let adhikarana: String
    let moolaPreview: String
}

struct EntryRecord: Identifiable, Hashable {
    var id: Int { entryIndex }
    let entryIndex: Int
    let entryId: String
    let heading: String
    let subSection: String
    let adhikarana: String
    let moola: String
    let bhashya: String
    let teeka: String
    let teekas: [String: String]
}

/// One place the query occurs — not one per verse — so a word that sits three
/// times in a ṭīkā answers three times, as the Android reader answers.
struct SearchHit: Identifiable, Hashable {
    var id: String { "\(bookId)-\(chapterNumber)-\(entryIndex)-\(layerEn)-\(matchIndex)" }
    let bookId: String
    let bookTitleSa: String
    let collection: String
    let chapterNumber: Int
    let entryIndex: Int
    let entryId: String
    let heading: String
    let layerSa: String
    let layerEn: String
    /// The ṭīkā the match sits in, so opening it can show that ṭīkā.
    let layerId: String
    let matchIndex: Int
    let snippetText: String
}

struct BookmarkItem: Identifiable, Hashable {
    var id: String { "\(bookId)-\(chapterNumber)-\(entryIndex)" }
    let bookId: String
    let bookTitleSa: String
    let collection: String
    let chapterNumber: Int
    let entryIndex: Int
    let entryId: String
    let heading: String
    let moolaPreview: String
}

struct ReadingState: Hashable {
    let bookId: String
    let chapterNumber: Int
    let entryIndex: Int
}

/** Where a book was left: its chapter, how far that is, and the verse's label. */
struct BookProgress: Equatable {
    var chapter: Int
    var percent: Int
    var heading: String
    /// The verse itself, so a grantha opens where reading stopped.
    var entryId: String
}

struct UserPrefs: Equatable {
    var themeMode: String // "system", "sepia", "light", "dark"
    var sepiaWarmth: Double
    var fontSize: Double
    var lineSpacing: Double
    var tourCompleted: Bool
    var uiLanguage: String = "sa" // "sa" | "en"
    /// The page is set in the bundled Noto Serif Devanagari unless this is off,
    /// in which case it is set in the device's own Devanagari.
    var granthaFont: Bool = true

    var lang: UILanguage { uiLanguage == "en" ? .en : .sa }
}

enum SanskritFormat {
    private static let digits: [Character] = ["०", "१", "२", "३", "४", "५", "६", "७", "८", "९"]

    static func toDevaNum(_ value: Int) -> String {
        toDevaNum(String(value))
    }

    static func toDevaNum(_ value: String) -> String {
        String(value.map { ch in
            if let ascii = ch.asciiValue, ascii >= 48, ascii <= 57 {
                return digits[Int(ascii - 48)]
            }
            return ch
        })
    }

    static func divisionTerms(bookId: String, collection: String) -> (String, String) {
        if bookId == "vishnu_sahasranama" {
            return ("विभागः", "विभागाः")
        }
        if collection == "stotra" {
            return ("स्तोत्रम्", "स्तोत्राणि")
        }
        switch bookId {
        case "isha", "vivekachudamani", "sarvavedanta_siddhanta":
            return ("विभागः", "विभागाः")
        case "kena_pada", "kena_vakya":
            return ("खण्डः", "खण्डाः")
        case "prashna":
            return ("प्रश्नः", "प्रश्नाः")
        case "mundaka":
            return ("मुण्डकम्", "मुण्डकानि")
        case "mandukya", "aparokshanubhuti", "shatashloki", "hastamalakiya_bhashya",
             "vedantasara", "hastamalakiyam", "shrutisarasamuddharanam":
            return ("प्रकरणम्", "प्रकरणानि")
        case "taittiriya":
            return ("वल्ली", "वल्ल्यः")
        case "vedantaparibhasha", "advaitasiddhi", "siddhantalesha":
            return ("परिच्छेदः", "परिच्छेदाः")
        case "vivaranaprameya":
            return ("सूत्रम्", "सूत्राणि")
        default:
            return ("अध्यायः", "अध्यायाः")
        }
    }

    static func formatDivisionCount(bookId: String, collection: String, count: Int, english: Bool = false) -> String {
        if english {
            let (sg, pl) = englishDivisionTerms(bookId: bookId, collection: collection)
            return "\(count) \(count == 1 ? sg : pl)"
        }
        let (sg, pl) = divisionTerms(bookId: bookId, collection: collection)
        return "\(toDevaNum(count)) \(count == 1 ? sg : pl)"
    }

    static func formatDivisionItem(bookId: String, collection: String, number: Int, english: Bool = false) -> String {
        if english {
            let (sg, _) = englishDivisionTerms(bookId: bookId, collection: collection)
            return "\(sg.capitalized) \(number)"
        }
        let (sg, _) = divisionTerms(bookId: bookId, collection: collection)
        return "\(sg) \(toDevaNum(number))"
    }

    /// English names for the divisions that the Sanskrit labels distinguish.
    static func englishDivisionTerms(bookId: String, collection: String) -> (String, String) {
        let (sg, _) = divisionTerms(bookId: bookId, collection: collection)
        switch sg {
        case "अध्यायः": return ("chapter", "chapters")
        case "विभागः": return ("part", "parts")
        case "खण्डः": return ("section", "sections")
        case "प्रश्नः": return ("question", "questions")
        case "मुण्डकम्": return ("mundaka", "mundakas")
        case "प्रकरणम्": return ("section", "sections")
        case "वल्ली": return ("valli", "vallis")
        case "परिच्छेदः": return ("chapter", "chapters")
        case "सूत्रम्": return ("sutra", "sutras")
        case "स्तोत्रम्": return ("hymn", "hymns")
        default: return ("section", "sections")
        }
    }
}

final class AppDatabase {
    private var corpusDb: OpaquePointer?
    private var userDb: OpaquePointer?

    init() {
        let corpusPath = Self.resolveCorpusPath()
        if sqlite3_open_v2(corpusPath, &corpusDb, SQLITE_OPEN_READONLY, nil) == SQLITE_OK {
            sqlite3_exec(corpusDb, "PRAGMA cache_size = -2000; PRAGMA mmap_size = 0;", nil, nil, nil)
        }

        let appSupport = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask).first!
            .appendingPathComponent("AdvaitaGranthaaH", isDirectory: true)
        try? FileManager.default.createDirectory(at: appSupport, withIntermediateDirectories: true)
        let userPath = appSupport.appendingPathComponent("user_data.sqlite").path
        if sqlite3_open(userPath, &userDb) == SQLITE_OK {
            let schema = """
            CREATE TABLE IF NOT EXISTS bookmarks (
                book_id TEXT NOT NULL,
                collection TEXT NOT NULL DEFAULT '',
                chapter_number INTEGER NOT NULL,
                entry_index INTEGER NOT NULL,
                entry_id TEXT NOT NULL,
                book_title_sa TEXT NOT NULL,
                heading TEXT NOT NULL,
                moola_preview TEXT NOT NULL,
                created_at TEXT NOT NULL DEFAULT (datetime('now')),
                PRIMARY KEY (book_id, chapter_number, entry_index)
            );
            CREATE TABLE IF NOT EXISTS reading_state (
                id INTEGER PRIMARY KEY CHECK (id = 1),
                book_id TEXT NOT NULL,
                chapter_number INTEGER NOT NULL,
                entry_index INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS book_progress (
                book_id TEXT PRIMARY KEY,
                chapter_number INTEGER NOT NULL DEFAULT 1,
                percent INTEGER NOT NULL DEFAULT 0,
                heading TEXT NOT NULL DEFAULT '',
                entry_id TEXT NOT NULL DEFAULT '',
                updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE TABLE IF NOT EXISTS prefs (
                id INTEGER PRIMARY KEY CHECK (id = 1),
                theme_mode TEXT NOT NULL DEFAULT 'system',
                sepia_warmth REAL NOT NULL DEFAULT 0.5,
                font_size REAL NOT NULL DEFAULT 19.0,
                line_spacing REAL NOT NULL DEFAULT 6.0,
                tour_completed INTEGER NOT NULL DEFAULT 0
            );
            INSERT OR IGNORE INTO prefs(id) VALUES (1);
            """
            sqlite3_exec(userDb, schema, nil, nil, nil)
            migrateUserDb()
        }
    }

    private func ensureColumn(table: String, column: String, definition: String) {
        var stmt: OpaquePointer?
        var exists = false
        if sqlite3_prepare_v2(userDb, "PRAGMA table_info(\(table))", -1, &stmt, nil) == SQLITE_OK {
            while sqlite3_step(stmt) == SQLITE_ROW {
                if colText(stmt, 1) == column {
                    exists = true
                    break
                }
            }
        }
        sqlite3_finalize(stmt)
        if !exists {
            sqlite3_exec(userDb, "ALTER TABLE \(table) ADD COLUMN \(column) \(definition)", nil, nil, nil)
        }
    }

    private func migrateUserDb() {
        ensureColumn(table: "prefs", column: "line_spacing", definition: "REAL NOT NULL DEFAULT 6.0")
        ensureColumn(table: "prefs", column: "tour_completed", definition: "INTEGER NOT NULL DEFAULT 0")
        ensureColumn(table: "prefs", column: "ui_language", definition: "TEXT NOT NULL DEFAULT 'sa'")
        ensureColumn(table: "prefs", column: "grantha_font", definition: "INTEGER NOT NULL DEFAULT 1")
        ensureColumn(table: "book_progress", column: "heading", definition: "TEXT NOT NULL DEFAULT ''")
        ensureColumn(table: "book_progress", column: "entry_id", definition: "TEXT NOT NULL DEFAULT ''")
        ensureColumn(table: "bookmarks", column: "collection", definition: "TEXT NOT NULL DEFAULT ''")
    }

    deinit {
        if let c = corpusDb { sqlite3_close(c) }
        if let u = userDb { sqlite3_close(u) }
    }

    private static func resolveCorpusPath() -> String {
        if let res = Bundle.main.path(forResource: "corpus", ofType: "sqlite") {
            return res
        }
        let dev = URL(fileURLWithPath: FileManager.default.currentDirectoryPath)
            .appendingPathComponent("resources/corpus.sqlite").path
        if FileManager.default.fileExists(atPath: dev) { return dev }
        let parentDev = URL(fileURLWithPath: FileManager.default.currentDirectoryPath)
            .appendingPathComponent("../resources/corpus.sqlite").path
        if FileManager.default.fileExists(atPath: parentDev) { return parentDev }
        return "corpus.sqlite"
    }

    private func colText(_ stmt: OpaquePointer?, _ idx: Int32) -> String {
        guard let cStr = sqlite3_column_text(stmt, idx) else { return "" }
        return String(cString: cStr)
    }

    func getPrefs() -> UserPrefs {
        var stmt: OpaquePointer?
        var prefs = UserPrefs(themeMode: "system", sepiaWarmth: 0.5, fontSize: 19.0, lineSpacing: 6.0, tourCompleted: false)
        if sqlite3_prepare_v2(userDb, "SELECT theme_mode, sepia_warmth, font_size, line_spacing, tour_completed, ui_language, grantha_font FROM prefs WHERE id = 1", -1, &stmt, nil) == SQLITE_OK {
            if sqlite3_step(stmt) == SQLITE_ROW {
                prefs.themeMode = colText(stmt, 0)
                prefs.sepiaWarmth = sqlite3_column_double(stmt, 1)
                prefs.fontSize = sqlite3_column_double(stmt, 2)
                prefs.lineSpacing = sqlite3_column_double(stmt, 3)
                prefs.tourCompleted = sqlite3_column_int(stmt, 4) != 0
                let lang = colText(stmt, 5)
                prefs.uiLanguage = lang == "en" ? "en" : "sa"
                prefs.granthaFont = sqlite3_column_int(stmt, 6) != 0
            }
        }
        sqlite3_finalize(stmt)
        return prefs
    }

    func savePrefs(_ p: UserPrefs) {
        var stmt: OpaquePointer?
        let sql = """
        INSERT INTO prefs (id, theme_mode, sepia_warmth, font_size, line_spacing, tour_completed, ui_language, grantha_font)
        VALUES (1, ?, ?, ?, ?, ?, ?, ?)
        ON CONFLICT(id) DO UPDATE SET
            theme_mode = excluded.theme_mode,
            sepia_warmth = excluded.sepia_warmth,
            font_size = excluded.font_size,
            line_spacing = excluded.line_spacing,
            tour_completed = excluded.tour_completed,
            ui_language = excluded.ui_language,
            grantha_font = excluded.grantha_font
        """
        if sqlite3_prepare_v2(userDb, sql, -1, &stmt, nil) == SQLITE_OK {
            sqlite3_bind_text(stmt, 1, p.themeMode, -1, SQLITE_TRANSIENT)
            sqlite3_bind_double(stmt, 2, p.sepiaWarmth)
            sqlite3_bind_double(stmt, 3, p.fontSize)
            sqlite3_bind_double(stmt, 4, p.lineSpacing)
            sqlite3_bind_int(stmt, 5, p.tourCompleted ? 1 : 0)
            sqlite3_bind_text(stmt, 6, p.uiLanguage, -1, SQLITE_TRANSIENT)
            sqlite3_bind_int(stmt, 7, p.granthaFont ? 1 : 0)
            sqlite3_step(stmt)
        }
        sqlite3_finalize(stmt)
    }

    func getCatalog() -> [BookSummary] {
        var books: [BookSummary] = []
        var stmt: OpaquePointer?
        let sql = "SELECT id, collection, title_sa, title_en, author_sa, prose_label_sa, teeka_options_json, chapter_count FROM books ORDER BY sort_order ASC, title_en ASC"
        if sqlite3_prepare_v2(corpusDb, sql, -1, &stmt, nil) == SQLITE_OK {
            while sqlite3_step(stmt) == SQLITE_ROW {
                let teekaJson = colText(stmt, 6)
                var opts: [TeekaOption] = []
                if let data = teekaJson.data(using: .utf8),
                   let arr = try? JSONSerialization.jsonObject(with: data) as? [[String: Any]] {
                    opts = arr.compactMap { dict in
                        guard let id = dict["id"] as? String, let name = dict["nameSa"] as? String else { return nil }
                        return TeekaOption(id: id, nameSa: name)
                    }
                }
                books.append(BookSummary(
                    id: colText(stmt, 0),
                    collection: colText(stmt, 1),
                    titleSa: colText(stmt, 2),
                    titleEn: colText(stmt, 3),
                    authorSa: colText(stmt, 4),
                    proseLabelSa: colText(stmt, 5),
                    teekaOptions: opts,
                    chapterCount: Int(sqlite3_column_int(stmt, 7))
                ))
            }
        }
        sqlite3_finalize(stmt)
        return books
    }

    func getChapters(bookId: String) -> [ChapterSummary] {
        var chapters: [ChapterSummary] = []
        var stmt: OpaquePointer?
        let sql = "SELECT number, title_sa FROM chapters WHERE book_id = ? ORDER BY number ASC"
        if sqlite3_prepare_v2(corpusDb, sql, -1, &stmt, nil) == SQLITE_OK {
            sqlite3_bind_text(stmt, 1, bookId, -1, SQLITE_TRANSIENT)
            while sqlite3_step(stmt) == SQLITE_ROW {
                chapters.append(ChapterSummary(
                    number: Int(sqlite3_column_int(stmt, 0)),
                    titleSa: colText(stmt, 1)
                ))
            }
        }
        sqlite3_finalize(stmt)
        return chapters
    }

    func getChapterToc(bookId: String, chapterNumber: Int) -> [TocItem] {
        var items: [TocItem] = []
        var stmt: OpaquePointer?
        let sql = "SELECT entry_index, entry_id, heading, sub_section, adhikarana, substr(moola, 1, 80) FROM entries WHERE book_id = ? AND chapter_number = ? ORDER BY entry_index ASC"
        if sqlite3_prepare_v2(corpusDb, sql, -1, &stmt, nil) == SQLITE_OK {
            sqlite3_bind_text(stmt, 1, bookId, -1, SQLITE_TRANSIENT)
            sqlite3_bind_int(stmt, 2, Int32(chapterNumber))
            while sqlite3_step(stmt) == SQLITE_ROW {
                items.append(TocItem(
                    entryIndex: Int(sqlite3_column_int(stmt, 0)),
                    entryId: colText(stmt, 1),
                    heading: colText(stmt, 2),
                    subSection: colText(stmt, 3),
                    adhikarana: colText(stmt, 4),
                    moolaPreview: colText(stmt, 5).replacingOccurrences(of: "\n", with: " ")
                ))
            }
        }
        sqlite3_finalize(stmt)
        return items
    }

    func getChapterEntries(bookId: String, chapterNumber: Int) -> [EntryRecord] {
        var entries: [EntryRecord] = []
        var stmt: OpaquePointer?
        let sql = "SELECT entry_index, entry_id, heading, sub_section, adhikarana, moola, bhashya, teeka, teekas_json FROM entries WHERE book_id = ? AND chapter_number = ? ORDER BY entry_index ASC"
        if sqlite3_prepare_v2(corpusDb, sql, -1, &stmt, nil) == SQLITE_OK {
            sqlite3_bind_text(stmt, 1, bookId, -1, SQLITE_TRANSIENT)
            sqlite3_bind_int(stmt, 2, Int32(chapterNumber))
            while sqlite3_step(stmt) == SQLITE_ROW {
                let teekasJson = colText(stmt, 8)
                var teekasMap: [String: String] = [:]
                if let data = teekasJson.data(using: .utf8),
                   let dict = try? JSONSerialization.jsonObject(with: data) as? [String: String] {
                    teekasMap = dict
                }
                entries.append(EntryRecord(
                    entryIndex: Int(sqlite3_column_int(stmt, 0)),
                    entryId: colText(stmt, 1),
                    heading: colText(stmt, 2),
                    subSection: colText(stmt, 3),
                    adhikarana: colText(stmt, 4),
                    moola: colText(stmt, 5),
                    bhashya: colText(stmt, 6),
                    teeka: colText(stmt, 7),
                    teekas: teekasMap
                ))
            }
        }
        sqlite3_finalize(stmt)
        return entries
    }

    /// Every place the query occurs, in this grantha or in all of them. Substring
    /// matching, because the FTS tokenizer would only find a word that starts
    /// with the query and miss `परब्रह्म`; Android matches substrings, and the
    /// two apps must answer with the same number.
    func searchCorpus(rawQuery: String, bookIdFilter: String? = nil) -> (Double, [SearchHit]) {
        let start = CFAbsoluteTimeGetCurrent()
        let query = rawQuery.trimmingCharacters(in: .whitespacesAndNewlines)
        if query.isEmpty { return (0, []) }

        let sql = """
        SELECT f.book_id, b.title_sa, b.collection, f.chapter_number, f.entry_index, f.entry_id,
               f.heading, f.adhikarana, f.moola, f.bhashya, f.teeka, f.teekas_json,
               b.teeka_options_json
        FROM entries f
        JOIN books b ON b.id = f.book_id
        WHERE (f.moola LIKE ?1 OR f.bhashya LIKE ?1 OR f.teeka LIKE ?1 OR f.teekas_json LIKE ?1
               OR f.heading LIKE ?1 OR f.adhikarana LIKE ?1)
        """
            + (bookIdFilter != nil ? " AND f.book_id = ?2\n" : "\n")
            + "ORDER BY b.sort_order ASC, f.chapter_number ASC, f.entry_index ASC"

        var hits: [SearchHit] = []
        var stmt: OpaquePointer?
        if sqlite3_prepare_v2(corpusDb, sql, -1, &stmt, nil) == SQLITE_OK {
            sqlite3_bind_text(stmt, 1, "%\(query)%", -1, SQLITE_TRANSIENT)
            if let bid = bookIdFilter {
                sqlite3_bind_text(stmt, 2, bid, -1, SQLITE_TRANSIENT)
            }
            while sqlite3_step(stmt) == SQLITE_ROW {
                let bookId = colText(stmt, 0)
                let bookTitleSa = colText(stmt, 1)
                let collection = colText(stmt, 2)
                let chapterNumber = Int(sqlite3_column_int(stmt, 3))
                let entryIndex = Int(sqlite3_column_int(stmt, 4))
                let entryId = colText(stmt, 5)
                let heading = colText(stmt, 6)
                let adhikarana = colText(stmt, 7)
                let moola = colText(stmt, 8)
                let bhashya = colText(stmt, 9)
                let teeka = colText(stmt, 10)
                let teekasJson = colText(stmt, 11)
                let optionsJson = colText(stmt, 12)

                var teekas: [(String, String, String)] = []
                var teekaOptions = ""
                if let data = teekasJson.data(using: .utf8),
                   let map = try? JSONSerialization.jsonObject(with: data) as? [String: String] {
                    var names: [String: String] = [:]
                    if let oData = optionsJson.data(using: .utf8),
                       let options = try? JSONSerialization.jsonObject(with: oData) as? [[String: Any]] {
                        for option in options {
                            if let id = option["id"] as? String, let name = option["nameSa"] as? String {
                                names[id] = name
                            }
                        }
                    }
                    for (id, text) in map.sorted(by: { $0.key < $1.key }) {
                        teekas.append((id, names[id] ?? "टीका", text))
                    }
                    teekaOptions = map.keys.sorted().first ?? ""
                }
                if teekas.isEmpty && !teeka.isEmpty {
                    teekas = [(teekaOptions, "टीका", teeka)]
                }

                // Code unit by code unit, as Android and the database do: a
                // Swift character is a whole cluster, and its comparison also
                // uses canonical equivalence, so `ब्रह्म` was missed inside
                // `ब्रह्मो` and in three places of one bhāṣya.
                func expand(_ layerSa: String, _ layerEn: String, _ text: String, _ layerId: String = "") {
                    if text.isEmpty { return }
                    let ns = text as NSString
                    for (matchIndex, found) in DevaSearch.ranges(in: text, query: query).enumerated() {
                        hits.append(SearchHit(
                            bookId: bookId,
                            bookTitleSa: bookTitleSa,
                            collection: collection,
                            chapterNumber: chapterNumber,
                            entryIndex: entryIndex,
                            entryId: entryId,
                            heading: heading,
                            layerSa: layerSa,
                            layerEn: layerEn,
                            layerId: layerId,
                            matchIndex: matchIndex,
                            snippetText: Self.snippet(ns, around: found)
                        ))
                    }
                }

                expand("मूलम्", "Moola", moola)
                expand("भाष्यम्", "Bhashya", bhashya)
                for (id, name, text) in teekas {
                    expand(name, "Teeka", text, id)
                }
            }
        }
        sqlite3_finalize(stmt)
        let elapsedMs = (CFAbsoluteTimeGetCurrent() - start) * 1000.0
        return (elapsedMs, hits)
    }

    /// The words around one occurrence, with the line breaks of the page flattened.
    private static func snippet(_ text: NSString, around range: NSRange, radius: Int = 60) -> String {
        let start = max(0, range.location - radius)
        let end = min(text.length, range.location + range.length + radius)
        let body = text.substring(with: NSRange(location: start, length: end - start))
            .replacingOccurrences(of: "\n", with: " ")
            .replacingOccurrences(of: "  ", with: " ")
        let prefix = start > 0 ? "…" : ""
        let suffix = end < text.length ? "…" : ""
        return prefix + body + suffix
    }

    /// How far every book has been read: the chapter it was left at and its
    /// whole percentage. A book with no row here has never been opened.
    func getBookProgress() -> [String: BookProgress] {
        var out: [String: BookProgress] = [:]
        var stmt: OpaquePointer?
        if sqlite3_prepare_v2(userDb, "SELECT book_id, chapter_number, percent, heading, entry_id FROM book_progress", -1, &stmt, nil) == SQLITE_OK {
            while sqlite3_step(stmt) == SQLITE_ROW {
                out[colText(stmt, 0)] = BookProgress(
                    chapter: Int(sqlite3_column_int(stmt, 1)),
                    percent: Int(sqlite3_column_int(stmt, 2)),
                    heading: colText(stmt, 3),
                    entryId: colText(stmt, 4)
                )
            }
        }
        sqlite3_finalize(stmt)
        return out
    }

    func saveBookProgress(_ bookId: String, chapter: Int, percent: Int, heading: String, entryId: String) {
        var stmt: OpaquePointer?
        let sql = """
        INSERT INTO book_progress (book_id, chapter_number, percent, heading, entry_id, updated_at)
        VALUES (?, ?, ?, ?, ?, CURRENT_TIMESTAMP)
        ON CONFLICT(book_id) DO UPDATE SET
            chapter_number = excluded.chapter_number,
            percent = excluded.percent,
            heading = excluded.heading,
            entry_id = excluded.entry_id,
            updated_at = CURRENT_TIMESTAMP
        """
        if sqlite3_prepare_v2(userDb, sql, -1, &stmt, nil) == SQLITE_OK {
            sqlite3_bind_text(stmt, 1, bookId, -1, SQLITE_TRANSIENT)
            sqlite3_bind_int(stmt, 2, Int32(chapter))
            sqlite3_bind_int(stmt, 3, Int32(max(0, min(100, percent))))
            sqlite3_bind_text(stmt, 4, heading, -1, SQLITE_TRANSIENT)
            sqlite3_bind_text(stmt, 5, entryId, -1, SQLITE_TRANSIENT)
            sqlite3_step(stmt)
        }
        sqlite3_finalize(stmt)
    }

    func getBookmarks() -> [BookmarkItem] {
        var list: [BookmarkItem] = []
        var stmt: OpaquePointer?
        let sql = "SELECT book_id, book_title_sa, collection, chapter_number, entry_index, entry_id, heading, moola_preview FROM bookmarks ORDER BY created_at DESC"
        if sqlite3_prepare_v2(userDb, sql, -1, &stmt, nil) == SQLITE_OK {
            while sqlite3_step(stmt) == SQLITE_ROW {
                list.append(BookmarkItem(
                    bookId: colText(stmt, 0),
                    bookTitleSa: colText(stmt, 1),
                    collection: colText(stmt, 2),
                    chapterNumber: Int(sqlite3_column_int(stmt, 3)),
                    entryIndex: Int(sqlite3_column_int(stmt, 4)),
                    entryId: colText(stmt, 5),
                    heading: colText(stmt, 6),
                    moolaPreview: colText(stmt, 7)
                ))
            }
        }
        sqlite3_finalize(stmt)
        return list
    }

    func toggleBookmark(_ item: BookmarkItem) -> Bool {
        var exists = false
        var stmt: OpaquePointer?
        if sqlite3_prepare_v2(userDb, "SELECT EXISTS(SELECT 1 FROM bookmarks WHERE book_id = ? AND chapter_number = ? AND entry_index = ?)", -1, &stmt, nil) == SQLITE_OK {
            sqlite3_bind_text(stmt, 1, item.bookId, -1, SQLITE_TRANSIENT)
            sqlite3_bind_int(stmt, 2, Int32(item.chapterNumber))
            sqlite3_bind_int(stmt, 3, Int32(item.entryIndex))
            if sqlite3_step(stmt) == SQLITE_ROW {
                exists = sqlite3_column_int(stmt, 0) != 0
            }
        }
        sqlite3_finalize(stmt)

        var mutStmt: OpaquePointer?
        if exists {
            if sqlite3_prepare_v2(userDb, "DELETE FROM bookmarks WHERE book_id = ? AND chapter_number = ? AND entry_index = ?", -1, &mutStmt, nil) == SQLITE_OK {
                sqlite3_bind_text(mutStmt, 1, item.bookId, -1, SQLITE_TRANSIENT)
                sqlite3_bind_int(mutStmt, 2, Int32(item.chapterNumber))
                sqlite3_bind_int(mutStmt, 3, Int32(item.entryIndex))
                sqlite3_step(mutStmt)
            }
            sqlite3_finalize(mutStmt)
            return false
        } else {
            if sqlite3_prepare_v2(userDb, "INSERT INTO bookmarks (book_id, book_title_sa, collection, chapter_number, entry_index, entry_id, heading, moola_preview) VALUES (?, ?, ?, ?, ?, ?, ?, ?)", -1, &mutStmt, nil) == SQLITE_OK {
                sqlite3_bind_text(mutStmt, 1, item.bookId, -1, SQLITE_TRANSIENT)
                sqlite3_bind_text(mutStmt, 2, item.bookTitleSa, -1, SQLITE_TRANSIENT)
                sqlite3_bind_text(mutStmt, 3, item.collection, -1, SQLITE_TRANSIENT)
                sqlite3_bind_int(mutStmt, 4, Int32(item.chapterNumber))
                sqlite3_bind_int(mutStmt, 5, Int32(item.entryIndex))
                sqlite3_bind_text(mutStmt, 6, item.entryId, -1, SQLITE_TRANSIENT)
                sqlite3_bind_text(mutStmt, 7, item.heading, -1, SQLITE_TRANSIENT)
                sqlite3_bind_text(mutStmt, 8, item.moolaPreview, -1, SQLITE_TRANSIENT)
                sqlite3_step(mutStmt)
            }
            sqlite3_finalize(mutStmt)
            return true
        }
    }

    func getReadingState() -> ReadingState? {
        var stmt: OpaquePointer?
        var rs: ReadingState?
        if sqlite3_prepare_v2(userDb, "SELECT book_id, chapter_number, entry_index FROM reading_state WHERE id = 1", -1, &stmt, nil) == SQLITE_OK {
            if sqlite3_step(stmt) == SQLITE_ROW {
                rs = ReadingState(
                    bookId: colText(stmt, 0),
                    chapterNumber: Int(sqlite3_column_int(stmt, 1)),
                    entryIndex: Int(sqlite3_column_int(stmt, 2))
                )
            }
        }
        sqlite3_finalize(stmt)
        return rs
    }

    func saveReadingState(_ rs: ReadingState) {
        var stmt: OpaquePointer?
        let sql = "INSERT INTO reading_state (id, book_id, chapter_number, entry_index) VALUES (1, ?, ?, ?) ON CONFLICT(id) DO UPDATE SET book_id = excluded.book_id, chapter_number = excluded.chapter_number, entry_index = excluded.entry_index"
        if sqlite3_prepare_v2(userDb, sql, -1, &stmt, nil) == SQLITE_OK {
            sqlite3_bind_text(stmt, 1, rs.bookId, -1, SQLITE_TRANSIENT)
            sqlite3_bind_int(stmt, 2, Int32(rs.chapterNumber))
            sqlite3_bind_int(stmt, 3, Int32(rs.entryIndex))
            sqlite3_step(stmt)
        }
        sqlite3_finalize(stmt)
    }
}
