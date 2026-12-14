import SwiftUI
import AppKit

private let websiteURL = URL(string: "https://advaita-granthaah.github.io/")!
private let githubURL = URL(string: "https://github.com/GranthaSangraha/Advaita-GranthaaH")!

private let collectionIDs: [String] = ["prasthana", "prakarana", "stotra", "shishya"]

/// How much of a row has to be on the page before it can be the row at the
/// top: a line's half, so a sliver left by a jump's correction never counts.
private let minVisibleLine: CGFloat = 8

/// Coordinate space of the reader's scrolling viewport (origin = top-left of
/// the visible area, so a row's frame turns negative as the user scrolls).
private let readerScrollSpace = "readerScrollViewport"

/// Reports each rendered row's frame in the reader viewport, so the reader can
/// follow the scroll position and the sidebar can follow it too. The page's
/// scroll position itself cannot report: a position set on the scroll view
/// places the page, but a scroll of the page is never reported back.
private struct ReaderEntryFramesKey: PreferenceKey {
    static var defaultValue: [Int: CGRect] = [:]
    static func reduce(value: inout [Int: CGRect], nextValue: () -> [Int: CGRect]) {
        value.merge(nextValue(), uniquingKeysWith: { $1 })
    }
}

private func tourSteps() -> [(title: String, desc: String)] {
    [
        (
            t("चत्वारः ग्रन्थवर्गाः", "Four collections"),
            t("वामपार्श्वे प्रस्थानत्रयी, प्रकरणग्रन्थाः, स्तोत्राणि, शिष्यग्रन्थाः च इति चत्वारः वर्गाः सन्ति ।",
              "The left sidebar holds the four collections: Prasthanatrayi, Prakarana Granthas, Stotras and Disciple Works.")
        ),
        (
            t("समग्रग्रन्थान्वेषणम्", "Search every text"),
            t("उपरि 'अन्वेषणम्' द्वारा ४० ग्रन्थेषु भाष्य-टीकासहितं द्रुतम् अन्वेषणं कर्तुं शक्यते ।",
              "Use Search at the top to search all 40 texts, including bhashya and teeka, instantly.")
        ),
        (
            t("वर्णः अक्षरविन्यासश्च", "Appearance and text"),
            t("‘अआ’ नुत्वा स्वतः, पत्रम्, शुक्लम्, रात्रिः इति वर्णं तथा अक्षरप्रमाणं परिवर्तयतु ।",
              "Open Aa to switch between System, Sepia, Light and Dark, and to change text size and line spacing.")
        ),
        (
            t("ग्रन्थचयनम्", "Choose a text"),
            t("कस्यचित् ग्रन्थस्य उपरि स्पृष्ट्वा पठनं प्रारभताम् । प्रत्येकस्य ग्रन्थस्य स्वकीयः विभागः दृश्यते ।",
              "Click any text to start reading. Each text keeps its own sections.")
        ),
        (
            t("पार्श्वे अध्ययनम्", "Read side by side"),
            t("पठन् ‘पार्श्वे’ इति विकल्पात् श्रीशाङ्करभाष्यं टीकां च पार्श्वयोः युगपत् पठितुं शक्यते ।",
              "While reading, turn on Side by side to read Shankara’s bhashya and the teeka together.")
        ),
        (
            t("चिह्नितानि अनुवर्तनं च", "Bookmarks and resume"),
            t("पठिताः श्लोकाः चिह्नयितुं शक्यन्ते, ‘अनुवर्तताम्’ द्वारा पूर्वपठितस्थलं प्रति गन्तुं शक्यते ।",
              "Bookmark verses as you read, and use Continue to return to where you left off.")
        ),
    ]
}

struct RootView: View {
    @EnvironmentObject var model: AppModel
    @Environment(\.colorScheme) var systemScheme
    /// Where the minimized search sits and the drag in hand. Kept in the model
    /// so a window change does not lose it.
    var barPosition: CGSize { model.searchBarPosition }
    var barDragging: CGSize { model.searchBarDragging }

    var pal: AppPalette {
        AppPalette.resolve(mode: model.prefs.themeMode, warmth: model.prefs.sepiaWarmth, systemScheme: systemScheme)
    }

    var body: some View {
        let lang = model.prefs.lang
        ZStack(alignment: .topTrailing) {
            pal.bg.ignoresSafeArea()

            if model.activeBook != nil {
                ReaderView(pal: pal, lang: lang)
                    .allowsHitTesting(model.tourStep == nil)
            } else {
                LibraryView(pal: pal, lang: lang)
                    .allowsHitTesting(model.tourStep == nil)
            }

            if model.showAaPanel {
                Button(action: { model.showAaPanel = false }) {
                    Color.black.opacity(0.001)
                        .ignoresSafeArea()
                        .contentShape(Rectangle())
                }
                .buttonStyle(.plain)
                AaPopover(pal: pal, lang: lang)
                    .padding(.top, 54)
                    .padding(.trailing, 16)
                    .transition(.opacity)
            }

            if let step = model.tourStep {
                TourOverlay(pal: pal, step: step, lang: lang)
            }

            if !model.toastMsg.isEmpty {
                VStack {
                    Spacer()
                    HStack {
                        Spacer()
                        Text(model.toastMsg)
                            .font(devaFont(13, weight: .semibold))
                            .foregroundColor(.white)
                            .padding(.horizontal, 14)
                            .padding(.vertical, 8)
                            .background(pal.accent)
                            .cornerRadius(10)
                            .padding(18)
                    }
            }
        }
        }
        .foregroundColor(pal.text)
        .focusEffectDisabled()
        .onExitCommand {
            if model.showAaPanel { model.showAaPanel = false }
        }
        .overlay {
            if model.showSearchSheet && !model.searchMinimized {
                ZStack {
                        // A click outside closes the search, unless it was
                        // minimized first.
                        Color.black.opacity(0.35)
                            .ignoresSafeArea()
                            .onTapGesture { model.closeSearch() }
                        SearchSheetView(
                            pal: pal,
                            lang: model.prefs.lang,
                            onClose: { model.closeSearch() },
                            onMinimize: { model.searchMinimized = true }
                        )
                        .environmentObject(model)
                    }
                }
            }
    }
}

/// The minimized search, in the bar it was minimized from.
///
/// The query and how many places hold it stay in the page's own bar — in the
/// library and in a grantha alike — so the answer is never lost when the sheet
/// is put away, and one click brings it back. Its ✕ drops the answer instead.
private struct MinimizedSearchChip: View {
    @EnvironmentObject var model: AppModel
    let pal: AppPalette

    var body: some View {
        HStack(spacing: 6) {
            Image(systemName: "magnifyingglass")
                .font(.system(size: 11, weight: .semibold))
                .foregroundColor(pal.accent)
            Text(model.searchHits.isEmpty
                 ? t("अन्वेषणम्", "Search")
                 : "\(num(model.searchHits.count)) · \(model.searchQuery)")
                .font(uiFont(12, weight: .semibold))
                .foregroundColor(pal.text)
                .lineLimit(1)
            Button { model.closeSearch() } label: {
                Text("✕").font(uiFont(11, weight: .bold))
            }
            .buttonStyle(.plain)
            .foregroundColor(pal.muted)
            .help(t("अन्वेषणं पिधत्त", "Close the search"))
        }
        .padding(.horizontal, 10)
        .padding(.vertical, 6)
        .background(pal.card)
        .cornerRadius(8)
        .overlay(RoundedRectangle(cornerRadius: 8).stroke(pal.accent.opacity(0.5), lineWidth: 1))
        .onTapGesture { model.searchMinimized = false }
        .help(t("अन्वेषणं पुनः उद्घाटय", "Open the search again"))
    }
}

struct LibraryView: View {
    @EnvironmentObject var model: AppModel
    @Environment(\.openWindow) var openWindow
    let pal: AppPalette
    let lang: UILanguage

    var filteredBooks: [BookSummary] {
        let q = model.libraryFilter.trimmingCharacters(in: .whitespacesAndNewlines)
        return model.catalog.filter { b in
            if !q.isEmpty {
                return b.titleSa.contains(q)
            }
            return b.collection == model.activeCollection
        }
    }

    var mixedAuthors: Bool {
        let authors = Set(model.catalog.filter { $0.collection == model.activeCollection }.map(\.authorSa))
        return authors.count > 1
    }

    var footerNote: String {
        let tagline = t("पूर्णतया अन्तर्जालरहितम्", "Fully offline")
        let version = (Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String) ?? ""
        return version.isEmpty ? tagline : "\(tagline) · \(version)"
    }

    var body: some View {
        VStack(spacing: 0) {
            // Topbar
            HStack(spacing: 10) {
                Text(t("अद्वैतग्रन्थाः", "Advaita GranthaaH"))
                    .font(uiFont(20, weight: .bold))
                    .foregroundColor(pal.accent)
                Spacer()
                if let rs = model.readingState {
                    Button {
                        model.openBook(rs.bookId, chapter: rs.chapterNumber, entryIndex: rs.entryIndex)
                    } label: {
                        HStack(spacing: 6) {
                            Image(systemName: "play.fill")
                                .font(.system(size: 10, weight: .bold))
                            Text(t("अनुवर्तताम्", "Continue"))
                                .font(uiFont(13, weight: .semibold))
                        }
                    }
                    .buttonStyle(PillButtonStyle(active: model.tourStep == 5, pal: pal))
                }
                if model.showSearchSheet && model.searchMinimized {
                    // Minimized: the search stays in the bar itself, so it is
                    // never lost and one click brings the answer back.
                    MinimizedSearchChip(pal: pal)
                } else {
                    Button {
                        model.openSearch()
                        model.showAaPanel = false
                    } label: {
                        Image(systemName: "magnifyingglass")
                            .font(.system(size: 13, weight: .semibold))
                    }
                    .help(t("अन्वेषणम् (⌘F)", "Search (⌘F)"))
                    .buttonStyle(PillButtonStyle(active: model.tourStep == 1, pal: pal))
                }

                Button {
                    openWindow(id: "main")
                } label: {
                    Image(systemName: "plus.square.on.square")
                        .font(.system(size: 13, weight: .semibold))
                }
                .help(t("नूतनसन्दर्भगवाक्षः (⌘N)", "New window (⌘N)"))
                .buttonStyle(PillButtonStyle(active: false, pal: pal))

                Button {
                    model.showAaPanel.toggle()
                } label: {
                    Text(t("अआ", "Aa"))
                        .font(uiFont(13, weight: .bold))
                }
                .help(t("प्रदर्शनम्", "Display"))
                .buttonStyle(PillButtonStyle(active: model.tourStep == 2, pal: pal))
            }
            .padding(.horizontal, 16)
            .padding(.vertical, 10)
            .background(pal.card)
            .overlay(Rectangle().frame(height: 1).foregroundColor(pal.border), alignment: .bottom)

            HStack(spacing: 0) {
                // Left Sidebar
                VStack(spacing: 6) {
                    VStack(spacing: 6) {
                        ForEach(collectionIDs, id: \.self) { col in
                            let count = model.catalog.filter { $0.collection == col }.count
                            let isActive = !model.showBookmarks && model.activeCollection == col
                            Button {
                                model.showBookmarks = false
                                model.activeCollection = col
                            } label: {
                                HStack {
                                    Text(collectionLabel(col))
                                        .font(uiFont(15, weight: .bold))
                                    Spacer()
                                    Text(num(count))
                                        .font(uiFont(13, weight: .semibold))
                                }
                                .padding(.horizontal, 12)
                                .padding(.vertical, 10)
                                .background(isActive ? pal.accentSoft : pal.bg)
                                .foregroundColor(isActive ? pal.accent : pal.text)
                                .cornerRadius(9)
                                .overlay(
                                    RoundedRectangle(cornerRadius: 9)
                                        .stroke(isActive ? pal.accent : pal.border, lineWidth: 1)
                                )
                            }
                            .buttonStyle(.plain)
                        }
                    }
                    .padding(model.tourStep == 0 ? 4 : 0)
                    .overlay(
                        RoundedRectangle(cornerRadius: 11)
                            .stroke(model.tourStep == 0 ? pal.accent : Color.clear, lineWidth: 2)
                    )

                    Spacer()

                    Text(footerNote)
                        .font(uiFont(10.5))
                        .foregroundColor(pal.muted)
                        .opacity(0.62)
                        .lineLimit(1)
                        .truncationMode(.tail)
                        .frame(maxWidth: .infinity, alignment: .leading)
                        .padding(.bottom, 7)

                    Rectangle()
                        .frame(height: 1)
                        .foregroundColor(pal.border)

                    HStack(spacing: 6) {
                        SidebarFooterButton(
                            pal: pal,
                            active: model.showBookmarks || model.tourStep == 5,
                            tooltip: t("चिह्नितानि", "Bookmarks"),
                            action: { model.showBookmarks.toggle() }
                        ) {
                            HStack(spacing: 4) {
                                Image(systemName: model.showBookmarks ? "star.fill" : "star")
                                    .font(.system(size: 12, weight: .semibold))
                                Text(num(model.bookmarks.count))
                                    .font(uiFont(11, weight: .semibold))
                            }
                        }

                        SidebarFooterButton(
                            pal: pal,
                            active: false,
                            tooltip: t("स्वागत-परिचयः", "Welcome tour"),
                            action: { model.tourStep = 0 }
                        ) {
                            NamasteIcon().frame(width: 15, height: 15)
                        }

                        SidebarFooterButton(
                            pal: pal,
                            active: false,
                            tooltip: t("अद्यतनानि", "Updates"),
                            action: { openWindow(id: "updates") }
                        ) {
                            Image(systemName: "arrow.triangle.2.circlepath")
                                .font(.system(size: 12, weight: .semibold))
                        }

                        Spacer(minLength: 0)

                        SidebarFooterButton(
                            pal: pal,
                            active: false,
                            tooltip: t("जालस्थानम्", "Website"),
                            action: { NSWorkspace.shared.open(websiteURL) }
                        ) {
                            Image(systemName: "globe")
                                .font(.system(size: 12.5, weight: .medium))
                        }

                        SidebarFooterButton(
                            pal: pal,
                            active: false,
                            tooltip: "GitHub",
                            action: { NSWorkspace.shared.open(githubURL) }
                        ) {
                            GitHubMark().frame(width: 14, height: 14)
                        }
                    }
                }
                .padding(12)
                .frame(width: 244)
                .background(pal.card)
                .overlay(Rectangle().frame(width: 1).foregroundColor(pal.border), alignment: .trailing)

                // Right Main Area
                VStack(spacing: 0) {
                    HStack {
                        let credit = sectionCredit(
                            for: model.activeCollection,
                            books: model.catalog.filter { $0.collection == model.activeCollection },
                            lang: lang
                        )
                        VStack(alignment: .leading, spacing: 2) {
                            Text(model.showBookmarks ? t("चिह्नितानि", "Bookmarks") : collectionLabel(model.activeCollection))
                                .font(uiFont(18, weight: .bold))
                            Text(model.showBookmarks
                                 ? t("चिह्निताः मन्त्राः श्लोकाश्च", "Bookmarked verses")
                                 : credit)
                                .font(uiFont(13))
                                .foregroundColor(pal.muted)
                        }
                        Spacer()
                        if !model.showBookmarks {
                            if model.tourStep != nil {
                                Text(model.libraryFilter.isEmpty ? t("ग्रन्थान्वेषणम्", "Search the library") : model.libraryFilter)
                                    .font(uiFont(14))
                                    .foregroundColor(model.libraryFilter.isEmpty ? pal.muted : pal.text)
                                    .frame(width: 260, alignment: .leading)
                                    .padding(.horizontal, 12)
                                    .padding(.vertical, 7)
                                    .background(pal.bg)
                                    .cornerRadius(10)
                                    .overlay(RoundedRectangle(cornerRadius: 10).stroke(pal.border, lineWidth: 1))
                            } else {
                                TextField(t("ग्रन्थान्वेषणम्", "Search the library"), text: $model.libraryFilter)
                                    .textFieldStyle(.plain)
                                    .font(uiFont(14))
                                    .padding(.horizontal, 12)
                                    .padding(.vertical, 7)
                                    .frame(width: 260)
                                    .background(pal.bg)
                                    .cornerRadius(10)
                                    .overlay(RoundedRectangle(cornerRadius: 10).stroke(pal.border, lineWidth: 1))
                            }
                        }
                    }
                    .padding(.horizontal, 20)
                    .padding(.vertical, 12)
                    .background(pal.card)
                    .overlay(Rectangle().frame(height: 1).foregroundColor(pal.border), alignment: .bottom)

                    ScrollView {
                        if model.showBookmarks {
                            bookmarksList
                        } else {
                            LazyVGrid(columns: [GridItem(.adaptive(minimum: 270), spacing: 14)], spacing: 14) {
                                ForEach(Array(filteredBooks.enumerated()), id: \.element.id) { idx, book in
                                    BookCard(
                                        book: book,
                                        pal: pal,
                                        lang: lang,
                                        showAuthor: mixedAuthors,
                                        highlighted: model.tourStep == 3 && idx == 0,
                                        percent: model.bookProgress[book.id]?.percent,
                                        heading: model.bookProgress[book.id]?.heading ?? "",
                                        resumeChapter: model.bookProgress[book.id]?.chapter,
                                        resumeEntryId: model.bookProgress[book.id]?.entryId
                                    ) {
                                        // A grantha with a place recorded opens
                                        // there, not at its first verse.
                                        let at = model.bookProgress[book.id]
                                        model.openBook(
                                            book.id,
                                            chapter: at?.chapter,
                                            entryId: at?.entryId
                                        )
                                    }
                                }
                            }
                            .padding(20)
                        }
                    }
                }
            }
        }
    }

    var bookmarksList: some View {
        VStack(spacing: 10) {
            if model.bookmarks.isEmpty {
                Text(t("चिह्नितानि न सन्ति । पठन् ☆ नुदतु ।", "No bookmarks yet. Tap ☆ while reading."))
                    .font(uiFont(15))
                    .foregroundColor(pal.muted)
                    .padding(.top, 60)
            } else {
                ForEach(model.bookmarks) { bm in
                    Button {
                        model.openBook(bm.bookId, chapter: bm.chapterNumber, entryIndex: bm.entryIndex)
                    } label: {
                        VStack(alignment: .leading, spacing: 4) {
                            HStack {
                                Text("\(bm.bookTitleSa) • \(bm.heading)")
                                    .font(devaFont(14, weight: .bold))
                                    .foregroundColor(pal.accent)
                                Spacer()
                                Text(SanskritFormat.formatDivisionItem(bookId: bm.bookId, collection: bm.collection, number: bm.chapterNumber, english: lang == .en))
                                    .font(uiFont(12))
                                    .foregroundColor(pal.muted)
                            }
                            Text(bm.moolaPreview)
                                .font(devaFont(14))
                                .foregroundColor(pal.text)
                                .lineLimit(2)
                        }
                        .padding(14)
                        .frame(maxWidth: .infinity, alignment: .leading)
                        .background(pal.card)
                        .cornerRadius(12)
                        .overlay(RoundedRectangle(cornerRadius: 12).stroke(pal.border, lineWidth: 1))
                    }
                    .buttonStyle(.plain)
                }
            }
        }
        .padding(20)
    }
}

struct BookCard: View {
    let book: BookSummary
    let pal: AppPalette
    let lang: UILanguage
    var showAuthor: Bool = false
    var highlighted: Bool = false
    /// How far the book has been read, or nil when it has never been opened.
    var percent: Int? = nil
    /// Where reading stopped, in the text's own words.
    var heading: String = ""
    /// The verse it stopped at, so the card opens there.
    var resumeChapter: Int? = nil
    var resumeEntryId: String? = nil
    let action: () -> Void

    /// The author sometimes carries its commentary in parentheses
    /// (e.g. श्रीशङ्करभगवत्पूज्यपादाः (श्रीचन्द्रशेखरभारतीव्याख्या)). Put that note on
    /// its own line so the commentary name is never cut off.
    private func splitAuthor(_ author: String) -> String {
        guard let range = author.range(of: " (") else { return author }
        let head = String(author[..<range.lowerBound])
        let tail = String(author[range.lowerBound...]).trimmingCharacters(in: .whitespaces)
        return head + "\n" + tail
    }

    var body: some View {
        Button(action: action) {
            VStack(alignment: .leading, spacing: 6) {
                Text(book.titleSa)
                    .font(devaFont(18, weight: .bold))
                    .foregroundColor(pal.text)
                    .lineLimit(1)
                    .minimumScaleFactor(0.85)
                    .truncationMode(.tail)
                if lang == .en {
                    Text(book.titleEn)
                        .font(.system(size: 12))
                        .foregroundColor(pal.muted)
                        .lineLimit(1)
                        .truncationMode(.tail)
                }
                HStack(spacing: 8) {
                    Text(SanskritFormat.formatDivisionCount(
                        bookId: book.id,
                        collection: book.collection,
                        count: book.chapterCount,
                        english: lang == .en
                    ))
                    .font(uiFont(13.5))
                    .foregroundColor(pal.muted)
                    Spacer(minLength: 4)
                    if book.teekaOptions.count > 1 {
                        Text(t("+\(num(book.teekaOptions.count)) व्याख्या", "+\(book.teekaOptions.count) commentaries"))
                            .font(uiFont(11, weight: .bold))
                            .foregroundColor(pal.accent)
                            .padding(.horizontal, 8)
                            .padding(.vertical, 3)
                            .background(pal.accentSoft)
                            .cornerRadius(999)
                    }
                }
                if showAuthor && !book.authorSa.isEmpty {
                    Text(splitAuthor(book.authorSa))
                        .font(devaFont(12.5))
                        .foregroundColor(pal.muted)
                        .lineLimit(2)
                }
                if !heading.isEmpty {
                    // In the accent, as the bar is: it is where you stopped,
                    // not another piece of the grantha's description.
                    Text(heading)
                        .font(devaFont(12.5))
                        .foregroundColor(pal.accent)
                        .lineLimit(1)
                        .truncationMode(.tail)
                }
                if let percent {
                    // How far the book has been read, at its own foot.
                    HStack(spacing: 8) {
                        GeometryReader { geo in
                            ZStack(alignment: .leading) {
                                Capsule().fill(pal.accent.opacity(0.18))
                                Capsule()
                                    .fill(pal.accent)
                                    .frame(width: max(0, geo.size.width * CGFloat(percent) / 100))
                            }
                        }
                        .frame(height: 3)
                        Text("\(num(percent))%")
                            .font(uiFont(11.5, weight: .bold))
                            .foregroundColor(pal.accent)
                    }
                    .frame(height: 14)
                }
                if !book.teekaOptions.isEmpty {
                    Text(book.teekaOptions.map(\.nameSa).joined(separator: " • "))
                        .font(devaFont(12))
                        .foregroundColor(pal.accent)
                        .lineLimit(2)
                        .truncationMode(.tail)
                }
            }
            .padding(16)
            .frame(maxWidth: .infinity, minHeight: 180, alignment: .topLeading)
            .background(pal.card)
            .clipShape(RoundedRectangle(cornerRadius: 14))
            .overlay(
                RoundedRectangle(cornerRadius: 14)
                    .stroke(highlighted ? pal.accent : pal.border, lineWidth: highlighted ? 2 : 1)
            )
        }
        .buttonStyle(.plain)
    }
}

/// Mutable scroll-following state for `ReaderView`. Held with `@StateObject`
/// because this toolchain cannot expand the `@State` macro (the rest of the
/// project avoids `@State` for the same reason); plain vars are enough since
/// the view never needs to redraw from these values.
private final class ReaderScrollTracker: ObservableObject {
    var lastTopRow: Int = -1
    /// The row the page was opened or jumped at, until it has landed there.
    var opening: Int?
    /// One correction is enough: at the end of a grantha the row cannot be at
    /// the top, and asking again would never land it.
    var corrected = false
}

struct ReaderView: View {
    @EnvironmentObject var model: AppModel
    @Environment(\.openWindow) var openWindow
    let pal: AppPalette
    let lang: UILanguage

    // Scroll-following state.
    @StateObject private var tracker = ReaderScrollTracker()

    var visibleToc: [TocItem] {
        if model.padas.isEmpty || model.activePada.isEmpty {
            return model.toc
        }
        return model.toc.filter { $0.subSection == model.activePada || $0.subSection.isEmpty }
    }

    /// Bookmarked (chapter, entryIndex) pairs for the open book, keyed so the
    /// star follows the row's own chapter across the whole flat list.
    var bookmarkedKeys: Set<String> {
        guard let book = model.activeBook else { return [] }
        return Set(
            model.bookmarks
                .filter { $0.bookId == book.id }
                .map { "\($0.chapterNumber)-\($0.entryIndex)" }
        )
    }

    /// The contents pane: every level is the grantha's own unit as a letter at
    /// the left, and the numbers it holds as little boxes — so a chapter, a
    /// section and a verse are a few boxes instead of full-size words that
    /// scroll, and the letter of each level stays where it is while its
    /// numbers scroll under it.
    private func contentsPane(book: BookSummary) -> some View {
        let chapterUnit = SanskritFormat.divisionTerms(bookId: book.id, collection: book.collection).0
        let chapterLetter = PaneLabels.letter(of: chapterUnit)
        let sectionLetter = model.padas.count > 1
            ? PaneLabels.sectionLetter(model.padas, bookId: book.id)
            : nil
        let items = visibleToc
        // The section's own opening is the section box above, not a box of
        // its own; the grid is the verses after it, each named by its own
        // number — a verse without one is a dot.
        let gridItems = items.filter { $0.subSection.isEmpty || $0.heading != $0.subSection }
        let verseLetter = PaneLabels.verseLetter(
            items.map(\.heading),
            section: sectionLetter,
            chapter: chapterLetter
        )
        let sectionName = items.first?.subSection ?? ""
        // The section's adhikaraṇas, in the order they are read: a sūtra
        // text is read by them, and the grid cannot show them.
        var adhikaranas: [(name: String, entryIndex: Int)] = []
        for item in items where !item.adhikarana.isEmpty {
            if !adhikaranas.contains(where: { $0.name == item.adhikarana }) {
                adhikaranas.append((item.adhikarana, item.entryIndex))
            }
        }
        let activeAdhikarana = items.first { $0.entryIndex == model.activeEntryIndex }?.adhikarana ?? ""

        return VStack(alignment: .leading, spacing: 0) {
            Text(t("विषयसूची", "Contents"))
                .font(devaFont(12.5, weight: .bold))
                .foregroundColor(pal.accent)
                .padding(.horizontal, 12)
                .padding(.top, 11)
                .padding(.bottom, 7)

            // The chapters: the unit's letter, one box per chapter.
            unitRow(letter: chapterLetter) {
                ForEach(model.chapters) { ch in
                    numberBox(num(ch.number), active: ch.number == model.activeChapterNum,
                              help: ch.titleSa) { model.selectChapter(ch.number) }
                }
            }

            // The sections of the chapter — a pāda, a brāhmaṇa, a khaṇḍa — as
            // the grantha itself names them.
            if let sectionLetter, model.padas.count > 1 {
                unitRow(letter: sectionLetter) {
                    ForEach(Array(model.padas.enumerated()), id: \.offset) { _, pada in
                        numberBox(PaneLabels.number(of: pada) ?? "·",
                                  active: pada == model.activePada,
                                  help: pada) { model.selectPada(pada) }
                    }
                }
            }

            Divider().background(pal.border).padding(.top, 6)

            verseGrid(items: gridItems, letter: verseLetter, sectionName: sectionName)

            if !adhikaranas.isEmpty {
                Divider().background(pal.border)
                adhikaranaList(adhikaranas, active: activeAdhikarana)
            }

            if let active = items.first(where: { $0.entryIndex == model.activeEntryIndex }) ?? items.first {
                caption(active)
            }
        }
        .frame(width: 280)
        .background(pal.card)
        .overlay(Rectangle().frame(width: 1).foregroundColor(pal.border), alignment: .trailing)
    }

    /// One level of the pane: its letter pinned at the left, and its numbers
    /// in one scrolling line beside it — the letter never scrolls away.
    private func unitRow<Boxes: View>(letter: String, @ViewBuilder boxes: () -> Boxes) -> some View {
        HStack(spacing: 7) {
            Text(letter)
                .font(devaFont(12.5, weight: .bold))
                .foregroundColor(pal.accent)
                .lineLimit(1)
                .frame(width: 24)
            ScrollView(.horizontal, showsIndicators: false) {
                HStack(spacing: 4) { boxes() }
                    .padding(.vertical, 2)
            }
            Spacer(minLength: 0)
        }
        .padding(.horizontal, 8)
        .padding(.vertical, 3)
    }

    /// The verses of the section being read: their letter as a sub-head above
    /// a grid of numbers — the numbers scroll, the letter stays.
    private func verseGrid(items: [TocItem], letter: String, sectionName: String) -> some View {
        ScrollViewReader { proxy in
            ScrollView {
                LazyVStack(alignment: .leading, spacing: 6, pinnedViews: [.sectionHeaders]) {
                    Section {
                        LazyVGrid(columns: verseColumns, alignment: .leading, spacing: 4) {
                            ForEach(Array(items.enumerated()), id: \.offset) { index, item in
                                numberBox(PaneLabels.verseNumber(of: item.heading) ?? "·",
                                          active: item.entryIndex == model.activeEntryIndex,
                                          help: item.heading) {
                                    if let row = model.rowOfEntry(chapterNumber: model.activeChapterNum,
                                                                  entryIndex: item.entryIndex) {
                                        model.selectRow(row)
                                    }
                                }
                                .id(index)
                            }
                        }
                        .padding(.leading, 31)
                    } header: {
                        HStack(spacing: 7) {
                            Text(letter)
                                .font(devaFont(12.5, weight: .bold))
                                .foregroundColor(pal.accent)
                                .frame(width: 24)
                            if !sectionName.isEmpty {
                                Text(sectionName)
                                    .font(devaFont(11.5))
                                    .foregroundColor(pal.muted)
                                    .lineLimit(1)
                            }
                        }
                        .frame(maxWidth: .infinity, alignment: .leading)
                        .padding(.vertical, 4)
                        .background(pal.card)
                    }
                }
                .padding(.horizontal, 8)
                .padding(.top, 4)
                .padding(.bottom, 8)
            }
            .onAppear { followToc(proxy, items: items) }
            .onChange(of: model.activeEntryIndex) { followToc(proxy, items: items) }
        }
    }

    /// The section's adhikaraṇas under its grid: a line each, the one being
    /// read filled, and a tap opens it. A grantha with none — the Gītā, the
    /// stotras — leaves the room empty, so the pane keeps its shape.
    private func adhikaranaList(_ items: [(name: String, entryIndex: Int)], active: String) -> some View {
        VStack(alignment: .leading, spacing: 0) {
            Text(t("अधिकरणानि", "Adhikaraṇas"))
                .font(uiFont(10.5, weight: .semibold))
                .foregroundColor(pal.muted)
                .padding(.horizontal, 12)
                .padding(.top, 6)
                .padding(.bottom, 2)
            ScrollView {
                LazyVStack(alignment: .leading, spacing: 2) {
                    ForEach(Array(items.enumerated()), id: \.offset) { _, item in
                        Button {
                            if let row = model.rowOfEntry(chapterNumber: model.activeChapterNum,
                                                          entryIndex: item.entryIndex) {
                                model.selectRow(row)
                            }
                        } label: {
                            Text(item.name)
                                .font(devaFont(11.5, weight: item.name == active ? .bold : .semibold))
                                .foregroundColor(item.name == active ? pal.accent : pal.text)
                                .lineLimit(2)
                                .frame(maxWidth: .infinity, alignment: .leading)
                                .padding(.horizontal, 7)
                                .padding(.vertical, 4)
                                .background(item.name == active ? pal.accentSoft : Color.clear)
                                .cornerRadius(6)
                        }
                        .buttonStyle(.plain)
                        .help(item.name)
                    }
                }
                .padding(.horizontal, 8)
                .padding(.bottom, 6)
            }
        }
        .frame(height: 180)
    }

    /// What the grantha calls one verse — सूत्रम्, मन्त्रः, श्लोकः — for the
    /// footer's step; a grantha whose headings name no word uses its own unit.
    private func verseWord(book: BookSummary) -> String {
        PaneLabels.verseWord(
            visibleToc.map(\.heading),
            fallback: SanskritFormat.divisionTerms(bookId: book.id, collection: book.collection).0
        )
    }

    /// Eight numbers to a line, each a square of its own size — a flexible
    /// column would shrink a box to the width of its number.
    private var verseColumns: [GridItem] {
        Array(repeating: GridItem(.fixed(24), spacing: 4), count: 8)
    }

    /// One number of the pane: a little box, filled when it is the one being
    /// read.
    private func numberBox(_ label: String, active: Bool, help: String, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            Text(label)
                .font(devaFont(11.5, weight: .semibold))
                .lineLimit(1)
                .minimumScaleFactor(0.75)
                .frame(width: 24, height: 24)
                .background(active ? pal.accentFill : pal.bg)
                .foregroundColor(active ? .white : pal.text)
                .cornerRadius(6)
                .overlay(
                    RoundedRectangle(cornerRadius: 6)
                        .stroke(active ? pal.accent : pal.border, lineWidth: 1)
                )
        }
        .buttonStyle(.plain)
        .help(help)
    }

    /// The verse being read, named under its grid — the one place the pane
    /// keeps words rather than numbers.
    private func caption(_ item: TocItem) -> some View {
        VStack(alignment: .leading, spacing: 2) {
            if !item.adhikarana.isEmpty {
                Text(item.adhikarana)
                    .font(devaFont(11, weight: .bold))
                    .foregroundColor(pal.accent)
                    .lineLimit(1)
            }
            Text(item.heading.isEmpty ? item.entryId : item.heading)
                .font(devaFont(12.5, weight: .bold))
                .foregroundColor(pal.text)
                .lineLimit(1)
            if !item.moolaPreview.isEmpty {
                Text(item.moolaPreview)
                    .font(devaFont(11.5))
                    .foregroundColor(pal.muted)
                    .lineLimit(1)
            }
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .padding(.horizontal, 12)
        .padding(.vertical, 9)
        .background(pal.card)
        .overlay(Rectangle().frame(height: 1).foregroundColor(pal.border), alignment: .top)
    }

    /// Keep the box being read in the grid, so the pane follows the page.
    private func followToc(_ proxy: ScrollViewProxy, items: [TocItem]) {
        if let index = items.firstIndex(where: { $0.entryIndex == model.activeEntryIndex }) {
            proxy.scrollTo(index, anchor: .center)
        }
    }

    /// The row the page's list opens at, and nothing more. The scroll view is
    /// never allowed to write it back: a position reported by the page would
    /// cancel the row a jump was asked to show, and the page is followed by
    /// its rows' frames instead.
    private var openPosition: Binding<Int?> {
        Binding(get: { model.openRow }, set: { _ in })
    }

    /// Analyse the frames reported by the visible rows: the row at the top edge
    /// of the viewport names the verse being read, so the sidebar follows it
    /// and the place is written. It never schedules a scroll of its own, so
    /// the page is only ever moved by the position it opens or jumps at.
    ///
    /// A row counts as the top only when a real part of it is on the page: a
    /// jump estimates and then corrects, and it leaves the verse before the
    /// target a sliver of a line above the fold — taking that sliver for the
    /// top wrote the verse before the one the reader had gone to, so a grantha
    /// opened again landed one verse back.
    private func handleEntryFrames(_ frames: [Int: CGRect], _ proxy: ScrollViewProxy) {
        guard !frames.isEmpty else { return }
        let ordered = frames.sorted { $0.value.minY < $1.value.minY }
        guard let first = ordered.first else { return }
        let top = ordered.first(where: { $0.value.maxY > minVisibleLine }) ?? first

        // The page must open at the verse's *first* row: a position estimates
        // its landing, so if the first layout leaves it a few rows away, one
        // scroll puts it there — once per open, and only near the row, so a
        // jump is never made across a page.
        if let opening = tracker.opening {
            if top.key == opening {
                tracker.opening = nil
            } else if !tracker.corrected, abs(top.key - opening) <= 40 {
                tracker.corrected = true
                proxy.scrollTo(opening, anchor: .top)
                return
            } else {
                tracker.opening = nil
            }
        }

        if top.key != tracker.lastTopRow {
            tracker.lastTopRow = top.key
            DispatchQueue.main.async { model.noteTopRow(top.key) }
        }
    }

    /// The row the page is opening or jumping at, remembered for the landing.
    private func noteOpening() {
        guard let row = model.openRow ?? model.jumpRow else { return }
        tracker.opening = row
        tracker.corrected = false
    }

    /// One row of the reader: a piece of a verse's card — its mūla, a piece
    /// of its bhāṣya or ṭīkā, or a piece of each side by side.
    ///
    /// The verse's card is drawn as its pieces are: the chapter's header
    /// above the chapter's first row, the card's own header and rounded top
    /// on the verse's first row, the body between, and the rounded bottom on
    /// the verse's last row. That is the one cost of the page opening at its
    /// place instead of jumping there.
    @ViewBuilder
    private func verseRow(rowIndex: Int, book: BookSummary) -> some View {
        let row = model.flatRows[rowIndex]
        let firstOfChapter = row.piece == 0
            && (rowIndex == 0 || model.flatRows[rowIndex - 1].chapterNumber != row.chapterNumber)
        VStack(alignment: .leading, spacing: 0) {
            if firstOfChapter {
                chapterHeaderRow(book: book, chapterNumber: row.chapterNumber)
                    .padding(.bottom, 16)
            }
            EntryRowView(
                row: row,
                book: book,
                pal: pal,
                lang: lang,
                isActive: row.chapterNumber == model.activeChapterNum
                    && row.entry.entryIndex == model.activeEntryIndex,
                isBookmarked: bookmarkedKeys.contains("\(row.chapterNumber)-\(row.entry.entryIndex)"),
                fontSize: model.prefs.fontSize,
                lineSpacing: model.prefs.lineSpacing
            )
            // The row's own card is what the follow reads — not the gap
            // below it, nor a chapter's header above it.
            .background(
                GeometryReader { geo in
                    Color.clear.preference(
                        key: ReaderEntryFramesKey.self,
                        value: [rowIndex: geo.frame(in: .named(readerScrollSpace))]
                    )
                }
            )
        }
        .padding(.bottom, row.piece == row.pieces - 1 ? 16 : 0)
    }

    var body: some View {
        if let book = model.activeBook {
            readerBody(book: book)
        }
    }

    /// Chapter header shown once at the first row of each chapter in the flat
    /// list (chapter title + which division it is).
    @ViewBuilder
    private func chapterHeaderRow(book: BookSummary, chapterNumber: Int) -> some View {
        let chTitle = model.chapters.first(where: { $0.number == chapterNumber })?.titleSa ?? ""
        VStack(alignment: .leading, spacing: 3) {
            Text("\(num(chapterNumber)). \(chTitle)")
                .font(devaFont(17, weight: .bold))
                .foregroundColor(pal.accent)
            Text(SanskritFormat.formatDivisionItem(
                bookId: book.id,
                collection: book.collection,
                number: chapterNumber,
                english: lang == .en
            ))
            .font(uiFont(12, weight: .semibold))
            .foregroundColor(pal.muted)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .padding(.top, 4)
        .padding(.bottom, 2)
    }

    @ViewBuilder
    private func readerBody(book: BookSummary) -> some View {
        let chapTitle = model.chapters.first(where: { $0.number == model.activeChapterNum })?.titleSa ?? ""

        VStack(spacing: 0) {
            // Reader Topbar
            HStack(spacing: 8) {
                Button { model.closeBookToLibrary() } label: {
                    Text(t("← ग्रन्थालयः", "← Library")).font(uiFont(13, weight: .semibold))
                }
                .buttonStyle(PillButtonStyle(active: false, pal: pal))
                .help(t("ग्रन्थालयः", "Library"))

                Button { model.showToc.toggle() } label: {
                    Text(t("☰ सूची", "☰ Contents"))
                        .font(uiFont(13, weight: .semibold))
                }
                .buttonStyle(PillButtonStyle(active: model.showToc, pal: pal))
                .help(t("विषयसूची", "Contents"))

                VStack(alignment: .leading, spacing: 1) {
                    Text(book.titleSa).font(devaFont(15, weight: .bold)).lineLimit(1)
                    Text(chapTitle).font(uiFont(12)).foregroundColor(pal.accent).lineLimit(1)
                }

                Spacer()

                viewGroup(book: book)
                    .help(t("दर्शनीयांशं चिनुत", "Choose what to show"))

                if model.showSearchSheet && model.searchMinimized {
                    // Minimized inside a grantha as well: the bar keeps the
                    // answer, so reading on does not lose it.
                    MinimizedSearchChip(pal: pal)
                } else {
                    Button { model.openSearch(); model.showAaPanel = false } label: {
                        Image(systemName: "magnifyingglass")
                            .font(.system(size: 13, weight: .semibold))
                    }
                    .buttonStyle(PillButtonStyle(active: false, pal: pal))
                    .help(t("अन्वेषणम् (⌘F)", "Search (⌘F)"))
                }

                Button { openWindow(id: "main") } label: {
                    Image(systemName: "plus.square.on.square")
                        .font(.system(size: 13, weight: .semibold))
                }
                .buttonStyle(PillButtonStyle(active: false, pal: pal))
                .help(t("नूतनसन्दर्भगवाक्षः (⌘N)", "New window (⌘N)"))

                Button { model.showAaPanel.toggle() } label: {
                    Text(t("अआ", "Aa")).font(uiFont(13, weight: .bold))
                }
                .buttonStyle(PillButtonStyle(active: true, pal: pal))
                .help(t("प्रदर्शनम्", "Display"))
            }
            .padding(.horizontal, 14)
            .padding(.vertical, 9)
            .background(pal.card)
            .overlay(Rectangle().frame(height: 1).foregroundColor(pal.border), alignment: .bottom)

            HStack(spacing: 0) {
                // Left contents pane: a letter for every level of the
                // grantha, and its numbers in little boxes.
                if model.showToc {
                    contentsPane(book: book)
                }

                // Right Reader Workspace
                VStack(spacing: 0) {
                    if !book.teekaOptions.isEmpty && model.showTeeka {
                        ScrollView(.horizontal, showsIndicators: false) {
                            HStack(spacing: 8) {
                                Text(t("व्याख्याः :", "Commentaries:"))
                                    .font(uiFont(12, weight: .semibold))
                                    .foregroundColor(pal.muted)
                                ForEach(book.teekaOptions) { opt in
                                    let active = opt.id == model.activeTeekaId
                                    Button {
                                        model.activeTeekaId = opt.id
                                    } label: {
                                        Text((active ? "✓ " : "") + opt.nameSa)
                                            .font(devaFont(12.5, weight: .semibold))
                                            .padding(.horizontal, 12)
                                            .padding(.vertical, 5)
                                            .background(active ? pal.accentFill : pal.bg)
                                            .foregroundColor(active ? .white : pal.text)
                                            .cornerRadius(999)
                                            .overlay(
                                                RoundedRectangle(cornerRadius: 999)
                                                    .stroke(active ? pal.accent : pal.border, lineWidth: 1)
                                            )
                                    }
                                    .buttonStyle(.plain)
                                }
                            }
                            .padding(.horizontal, 18)
                            .padding(.vertical, 8)
                        }
                        .background(pal.card)
                        .overlay(Rectangle().frame(height: 1).foregroundColor(pal.border), alignment: .bottom)
                    }

                    if model.padas.count > 1 || (!model.activePada.isEmpty && (model.hasPrevSection() || model.hasNextSection())) {
                        HStack(spacing: 8) {
                            if !model.activePada.isEmpty {
                                Text(model.activePada)
                                    .font(devaFont(12.5, weight: .bold))
                                    .foregroundColor(pal.accent)
                            }
                            Spacer()
                            if model.hasPrevSection() {
                                Button {
                                    model.jumpToPrevSection()
                                } label: {
                                    Text(book.id == "brahmasutra"
                                         ? t("↑ पूर्वः पादः", "↑ Previous pada")
                                         : t("↑ पूर्वः विभागः", "↑ Previous section"))
                                        .font(uiFont(12, weight: .bold))
                                }
                                .buttonStyle(PillButtonStyle(active: false, pal: pal))
                            }
                            if model.hasNextSection() {
                                Button {
                                    model.jumpToNextSection()
                                } label: {
                                    Text(book.id == "brahmasutra"
                                         ? t("अग्रिमः पादः ↓", "Next pada ↓")
                                         : t("अग्रिमः विभागः ↓", "Next section ↓"))
                                        .font(uiFont(12, weight: .bold))
                                }
                                .buttonStyle(PillButtonStyle(active: true, pal: pal))
                            }
                        }
                        .padding(.horizontal, 18)
                        .padding(.vertical, 6)
                        .background(pal.card)
                        .overlay(Rectangle().frame(height: 1).foregroundColor(pal.border), alignment: .bottom)
                    }

                    // The rows are the grantha's pieces. A grantha opened over
                    // another is a new page's list, which starts at its row —
                    // a position, not a jump — while a jump within the page is
                    // the reader's, which estimates the rows behind the page
                    // instead of measuring them.
                    ScrollViewReader { proxy in
                        ScrollView {
                            LazyVStack(spacing: 0) {
                                ForEach(0..<model.flatRows.count, id: \.self) { rowIndex in
                                    verseRow(rowIndex: rowIndex, book: book)
                                        .id(rowIndex)
                                }
                            }
                            .padding(20)
                            .scrollTargetLayout()
                        }
                        .id(book.id)
                        .coordinateSpace(name: readerScrollSpace)
                        .scrollPosition(id: openPosition, anchor: .top)
                        .onChange(of: model.jumpToken) {
                            guard let row = model.jumpRow else { return }
                            proxy.scrollTo(row, anchor: .top)
                        }
                        .onPreferenceChange(ReaderEntryFramesKey.self) { frames in
                            handleEntryFrames(frames, proxy)
                        }
                        .onAppear { noteOpening() }
                        .onChange(of: model.openRow) { _, value in
                            if value != nil { noteOpening() }
                        }
                        .onChange(of: model.jumpToken) { noteOpening() }
                    }

                    // Fixed reader footer: the verse before and the verse after
                    // the one at the top of the page. The pāda's own step is
                    // the bar above the page, so nothing here repeats it; the
                    // verse's word is the grantha's own (सूत्रम्, मन्त्रः,
                    // श्लोकः), and the step walks on across the end of a pāda.
                    HStack {
                        if let verse = model.readingVerseIndex, model.hasPrevEntry(verse: verse) {
                            Button { model.jumpToPrevEntry(verse: verse) } label: {
                                Text(t("← पूर्वः \(verseWord(book: book))", "← Previous"))
                                    .font(uiFont(13, weight: .bold))
                            }
                            .buttonStyle(PillButtonStyle(active: false, pal: pal))
                        }
                        Spacer()
                        if let verse = model.readingVerseIndex, model.hasNextEntry(verse: verse) {
                            Button { model.jumpToNextEntry(verse: verse) } label: {
                                Text(t("अग्रिमः \(verseWord(book: book)) →", "Next →"))
                                    .font(uiFont(13, weight: .bold))
                            }
                            .buttonStyle(PillButtonStyle(active: true, pal: pal, solid: true))
                        }
                    }
                    .padding(.horizontal, 18)
                    .padding(.vertical, 8)
                    .background(pal.card)
                    .overlay(Rectangle().frame(height: 1).foregroundColor(pal.border), alignment: .top)
                }
            }
        }
    }

    private func viewGroup(book: BookSummary) -> some View {
        HStack(spacing: 0) {
            Text(t("दृश्यम्", "View"))
                .font(uiFont(11.5, weight: .semibold))
                .foregroundColor(pal.muted)
                .padding(.horizontal, 9)
                .frame(maxHeight: .infinity)

            groupDivider
            groupToggle(t("मूलम्", "Moola"), on: model.showMoola) { model.showMoola.toggle() }
            groupDivider
            groupToggle(t("भाष्यम्", "Bhashya"), on: model.showBhashya) { model.showBhashya.toggle() }

            if !book.teekaOptions.isEmpty {
                groupDivider
                groupToggle(t("टीका", "Teeka"), on: model.showTeeka) { model.showTeeka.toggle() }
                groupDivider
                groupToggle(t("पार्श्वे", "Side"), on: model.sideBySide) { model.sideBySide.toggle() }
            }
        }
        .frame(height: 28)
        .background(pal.bg)
        .clipShape(RoundedRectangle(cornerRadius: 8))
        .overlay(RoundedRectangle(cornerRadius: 8).stroke(pal.border, lineWidth: 1))
    }

    private var groupDivider: some View {
        Rectangle()
            .frame(width: 1)
            .foregroundColor(pal.border)
    }

    private func groupToggle(_ label: String, on: Bool, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            Text(label)
                .font(uiFont(12.5, weight: .semibold))
                .foregroundColor(on ? pal.accent : pal.text)
                .padding(.horizontal, 10)
                .frame(maxHeight: .infinity)
                .background(on ? pal.accentSoft : Color.clear)
                .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
    }
}

struct EntryRowView: View {
    @EnvironmentObject var model: AppModel
    let row: FlatRow
    let book: BookSummary
    let pal: AppPalette
    let lang: UILanguage
    let isActive: Bool
    let isBookmarked: Bool
    let fontSize: CGFloat
    let lineSpacing: CGFloat

    /// The verse's card opens on its first row, and closes on its last.
    var showsHeader: Bool { row.piece == 0 }
    var isLastRow: Bool { row.piece == row.pieces - 1 }

    var teekaName: String {
        book.teekaOptions.first(where: { $0.id == model.activeTeekaId })?.nameSa ?? t("टीका", "Teeka")
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            if showsHeader { header }

            if !row.cells.isEmpty {
                HStack(alignment: .top, spacing: 14) {
                    ForEach(Array(row.cells.enumerated()), id: \.offset) { _, cell in
                        cellView(cell)
                    }
                }
                .padding(.top, showsHeader || row.cells.contains { $0.piece == 0 } ? 12 : 0)
            }
        }
        .padding(.horizontal, 20)
        .padding(.top, showsHeader ? 20 : 0)
        .padding(.bottom, isLastRow ? 20 : 0)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(pal.card, in: cardShape)
        .overlay(
            CardEdgeBorder(radius: 16, first: showsHeader, last: isLastRow)
                .stroke(isActive ? pal.accent : pal.border, lineWidth: isActive ? 2 : 1)
        )
    }

    /// The card's corners: rounded on the verse's first and last rows, square
    /// on the rows between, with no gap between them, so the pieces draw one
    /// card.
    private var cardShape: UnevenRoundedRectangle {
        UnevenRoundedRectangle(
            topLeadingRadius: showsHeader ? 16 : 0,
            bottomLeadingRadius: isLastRow ? 16 : 0,
            bottomTrailingRadius: isLastRow ? 16 : 0,
            topTrailingRadius: showsHeader ? 16 : 0,
            style: .continuous
        )
    }

    private var header: some View {
        HStack(spacing: 6) {
            if !row.entry.adhikarana.isEmpty {
                HStack(spacing: 4) {
                    Text(row.entry.adhikarana)
                        .font(devaFont(12, weight: .bold))
                        .foregroundColor(pal.accent)
                    if model.hasPrevAdhikarana(verse: row.verseIndex) {
                        Button { model.jumpToPrevAdhikarana(verse: row.verseIndex) } label: {
                            Text("↑")
                                .font(devaFont(12, weight: .bold))
                                .foregroundColor(pal.accent)
                        }
                        .buttonStyle(.plain)
                    }
                    if model.hasNextAdhikarana(verse: row.verseIndex) {
                        Button { model.jumpToNextAdhikarana(verse: row.verseIndex) } label: {
                            Text("↓")
                                .font(devaFont(12, weight: .bold))
                                .foregroundColor(pal.accent)
                        }
                        .buttonStyle(.plain)
                    }
                }
                .padding(.horizontal, 8)
                .padding(.vertical, 3)
                .background(pal.accentSoft)
                .cornerRadius(6)
            }
            HStack(spacing: 4) {
                Text(row.entry.heading.isEmpty ? row.entry.entryId : row.entry.heading)
                    .font(devaFont(13, weight: .bold))
                    .foregroundColor(pal.accent)
                if model.hasPrevEntry(verse: row.verseIndex) {
                    Button { model.jumpToPrevEntry(verse: row.verseIndex) } label: {
                        Text("↑")
                            .font(devaFont(12, weight: .bold))
                            .foregroundColor(pal.accent)
                            .padding(.horizontal, 5)
                            .padding(.vertical, 1)
                            .background(pal.accentSoft)
                            .cornerRadius(4)
                    }
                    .buttonStyle(.plain)
                }
                if model.hasNextEntry(verse: row.verseIndex) {
                    Button { model.jumpToNextEntry(verse: row.verseIndex) } label: {
                        Text("↓")
                            .font(devaFont(12, weight: .bold))
                            .foregroundColor(pal.accent)
                            .padding(.horizontal, 5)
                            .padding(.vertical, 1)
                            .background(pal.accentSoft)
                            .cornerRadius(4)
                    }
                    .buttonStyle(.plain)
                }
            }
            Spacer()
            Button { model.copyWithCitation(row.entry) } label: {
                HStack(spacing: 5) {
                    Image(systemName: "doc.on.doc")
                        .font(.system(size: 10.5, weight: .semibold))
                    Text(t("प्रतिलिपिः", "Copy"))
                        .font(uiFont(12, weight: .semibold))
                }
            }
            .buttonStyle(PillButtonStyle(active: false, pal: pal))
            .help(t("उद्धरणसहितं प्रतिलिपिं करोतु", "Copy with citation"))

            Button { model.toggleBookmark(for: row.entry, chapterNumber: row.chapterNumber) } label: {
                Text(isBookmarked ? "★" : "☆").font(devaFont(14, weight: .bold))
            }
            .buttonStyle(PillButtonStyle(active: isBookmarked, pal: pal))
        }
    }

    @ViewBuilder
    private func cellView(_ cell: RowCell) -> some View {
        if cell.layer == .blank {
            // The column whose pieces are spent: it keeps its room, so the
            // other column's later pieces stay in their own column.
            Color.clear
                .frame(maxWidth: .infinity, maxHeight: .infinity)
        } else if cell.layer == .moola {
            // The verse's own words stand in the card itself, not in a box,
            // and its last piece closes them with the card's rule.
            VStack(alignment: .leading, spacing: 10) {
                marked(cell.text, query: model.searchQuery, pal: pal)
                    .font(devaFont(fontSize * 1.15, weight: .semibold))
                    .lineSpacing(lineSpacing)
                    .textSelection(.enabled)
                    .frame(maxWidth: .infinity, alignment: .leading)
                    // A paragraph of the verse keeps its blank line.
                    .padding(.top, cell.newParagraph ? fontSize * 1.15 : 0)
                if cell.piece == cell.pieces - 1 {
                    Divider().background(pal.border)
                }
            }
        } else {
            boxCell(cell)
        }
    }

    /// A piece of a bhāṣya or a ṭīkā in its own box: the label and the top of
    /// the box on the text's first piece, the bottom on its last, and the
    /// sides on each — so the pieces draw one box.
    private func boxCell(_ cell: RowCell) -> some View {
        let bhashya = cell.layer == .bhashya
        // One paragraph of the text: a blank line in the corpus is the gap the
        // design draws between paragraphs, so it is drawn as that gap — the
        // line spacing and a little more — rather than as a whole empty line,
        // which set the ṭīkā's every sentence a line apart.
        let paragraphs = cell.text.components(separatedBy: "\n\n").filter { !$0.isEmpty }
        return VStack(alignment: .leading, spacing: 6) {
            if cell.piece == 0 {
                Text("॥ \(bhashya ? book.proseLabelSa : teekaName) ॥")
                    .font(devaFont(13, weight: .bold))
                    .foregroundColor(pal.accent)
            }
            // The paragraphs carry their own gap: the stack's six points would
            // be added to it, so a paragraph break stood twice as far apart
            // as the design draws it.
            VStack(alignment: .leading, spacing: 0) {
                ForEach(Array(paragraphs.enumerated()), id: \.offset) { index, paragraph in
                    marked(paragraph, query: model.searchQuery, pal: pal)
                        .font(devaFont(fontSize))
                        .lineSpacing(lineSpacing)
                        .textSelection(.enabled)
                        .frame(maxWidth: .infinity, alignment: .leading)
                        // A ṭīkā as broken by its edition has a paragraph
                        // after almost every sentence, so the gap is half the
                        // line spacing and a little, not a whole line: a gap
                        // that could be set as wide as the line looked like
                        // the line spacing itself, doubled.
                        .padding(.top, index == 0 ? 0 : lineSpacing / 2 + 3)
                }
            }
        }
        .padding(.horizontal, 14)
        .padding(.top, cell.piece == 0 ? 14 : lineSpacing + 6)
        .padding(.bottom, cell.piece == cell.pieces - 1 ? 14 : 0)
        // The box is as tall as its own text: two columns of unequal length
        // stand side by side with the shorter one ending where it ends, not
        // stretched down to the taller one's foot as an empty frame.
        .frame(maxWidth: .infinity, alignment: .topLeading)
        .background(bhashya ? pal.bhashyaBg : pal.bg, in: boxShape(cell))
        .overlay(
            CardEdgeBorder(radius: 12, first: cell.piece == 0, last: cell.piece == cell.pieces - 1)
                .stroke(bhashya ? pal.accent.opacity(0.6) : pal.border, lineWidth: 1)
        )
    }

    private func boxShape(_ cell: RowCell) -> UnevenRoundedRectangle {
        UnevenRoundedRectangle(
            topLeadingRadius: cell.piece == 0 ? 12 : 0,
            bottomLeadingRadius: cell.piece == cell.pieces - 1 ? 12 : 0,
            bottomTrailingRadius: cell.piece == cell.pieces - 1 ? 12 : 0,
            topTrailingRadius: cell.piece == 0 ? 12 : 0,
            style: .continuous
        )
    }
}

/// The outline of a card drawn across its rows: the top edge and its corners
/// on the first row, the bottom edge and its corners on the last, and the two
/// sides on every row — so the pieces between them carry no line of their own.
struct CardEdgeBorder: Shape {
    let radius: CGFloat
    let first: Bool
    let last: Bool

    func path(in rect: CGRect) -> Path {
        var path = Path()
        let inset: CGFloat = 0.75
        let left = rect.minX + inset
        let right = rect.maxX - inset
        let top = rect.minY + (first ? inset : 0)
        let bottom = rect.maxY - (last ? inset : 0)
        let r = min(radius, rect.height / 2)

        // The two sides, from below the top corner to above the bottom one.
        path.move(to: CGPoint(x: left, y: top + (first ? r : 0)))
        path.addLine(to: CGPoint(x: left, y: bottom - (last ? r : 0)))
        path.move(to: CGPoint(x: right, y: top + (first ? r : 0)))
        path.addLine(to: CGPoint(x: right, y: bottom - (last ? r : 0)))
        if first {
            path.move(to: CGPoint(x: left, y: top + r))
            path.addQuadCurve(to: CGPoint(x: left + r, y: top), control: CGPoint(x: left, y: top))
            path.addLine(to: CGPoint(x: right - r, y: top))
            path.addQuadCurve(to: CGPoint(x: right, y: top + r), control: CGPoint(x: right, y: top))
        }
        if last {
            path.move(to: CGPoint(x: left, y: bottom - r))
            path.addQuadCurve(to: CGPoint(x: left + r, y: bottom), control: CGPoint(x: left, y: bottom))
            path.addLine(to: CGPoint(x: right - r, y: bottom))
            path.addQuadCurve(to: CGPoint(x: right, y: bottom - r), control: CGPoint(x: right, y: bottom))
        }
        return path
    }
}

/// Renders long Devanagari prose in bounded-length paragraphs so SwiftUI/CoreText
/// never hits the long-Text Indic glyph-shaping/ligature breakdown.
/// The text with the word searched for marked as a highlighter marks paper:
/// bright yellow behind it, dark ink on it, so it is found at a glance.
func marked(_ raw: String, query: String, pal: AppPalette) -> Text {
    // Source line breaks include verse pādas as well as commentary. Preserve
    // them so verses keep their original lines; gloss dash breaks are already
    // handled in the shared corpus.
    let text = raw
    let trimmed = query.trimmingCharacters(in: .whitespacesAndNewlines)
    if trimmed.count < 2 { return Text(text) }
    let ns = text as NSString
    let ranges = DevaSearch.ranges(in: text, query: trimmed)
    if ranges.isEmpty { return Text(text) }

    var out = AttributedString()
    var cursor = 0
    func plain(_ text: String) {
        // The break marks are put in after the match is found, never before,
        // or they would split the very word being marked.
        out += AttributedString(DevaBreak.breakable(text))
    }
    for found in ranges {
        if found.location > cursor {
            plain(ns.substring(with: NSRange(location: cursor, length: found.location - cursor)))
        }
        var hit = AttributedString(DevaBreak.breakable(ns.substring(with: found)))
        hit.backgroundColor = Color(red: 1.0, green: 0.92, blue: 0.23)
        hit.foregroundColor = Color(red: 0.10, green: 0.07, blue: 0.04)
        out += hit
        cursor = found.location + found.length
    }
    if cursor < ns.length {
        plain(ns.substring(from: cursor))
    }
    return Text(out)
}

struct AaPopover: View {
    @EnvironmentObject var model: AppModel
    let pal: AppPalette
    let lang: UILanguage

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            HStack {
                Text(t("प्रदर्शनम्", "Display"))
                    .font(uiFont(14, weight: .bold))
                Spacer()
                Button { model.showAaPanel = false } label: { Text("✕") }
                    .buttonStyle(PillButtonStyle(active: false, pal: pal))
            }

            VStack(alignment: .leading, spacing: 5) {
                Text(t("भाषा", "Language"))
                    .font(uiFont(10.5, weight: .semibold))
                    .foregroundColor(pal.muted)
                HStack(spacing: 6) {
                    langBtn(.sa)
                    langBtn(.en)
                }
            }

            HStack(spacing: 6) {
                themeBtn(t("स्वतः", "System"), "system")
                themeBtn(t("पत्रम्", "Sepia"), "sepia")
                themeBtn(t("शुक्लम्", "Light"), "light")
                themeBtn(t("रात्रिः", "Dark"), "dark")
            }

            VStack(alignment: .leading, spacing: 5) {
                Text(t("अक्षर-वंशः", "Typeface"))
                    .font(uiFont(10.5, weight: .semibold))
                    .foregroundColor(pal.muted)
                HStack(spacing: 6) {
                    // The page in the bundled serif, or in the device's own
                    // Devanagari. The chrome keeps the device's face either
                    // way, so only the scripture is set in the serif.
                    faceBtn(t("ग्रन्थाक्षरम्", "Grantha serif"), on: model.prefs.granthaFont)
                    faceBtn(t("यन्त्राक्षरम्", "Device face"), on: !model.prefs.granthaFont)
                }
                // A line in the chosen face, so the difference is seen as it is
                // chosen rather than after closing the panel.
                Text("ब्रह्मसत्यं जगन्मिथ्या जीवो ब्रह्मैव नापरः ॥")
                    .font(devaFont(14))
                    .foregroundColor(pal.text)
                    .lineLimit(1)
                    .minimumScaleFactor(0.7)
            }

            if model.prefs.themeMode == "sepia" {
                VStack(alignment: .leading, spacing: 4) {
                    HStack(spacing: 2) {
                        Text("\(t("पत्रोष्णता", "Sepia warmth")) : \(num(Int(model.prefs.sepiaWarmth * 100)))%")
                            .font(uiFont(12))
                            .foregroundColor(pal.muted)
                        resetGlyph(
                            enabled: abs(model.prefs.sepiaWarmth - 0.5) > 0.001,
                            help: t("पत्रोष्णतां ५०% इति पुनःस्थापय", "Reset sepia warmth to 50%")
                        ) {
                            model.prefs.sepiaWarmth = 0.5
                            model.savePrefs()
                        }
                        Spacer(minLength: 0)
                    }
                    Slider(value: $model.prefs.sepiaWarmth, in: 0...1, step: 0.05)
                        .onChange(of: model.prefs.sepiaWarmth) { model.savePrefs() }
                }
            }

            VStack(alignment: .leading, spacing: 4) {
                HStack(spacing: 2) {
                    Text("\(t("अक्षरप्रमाणम्", "Text size")) : \(num(Int(model.prefs.fontSize)))")
                        .font(uiFont(12))
                        .foregroundColor(pal.muted)
                    resetGlyph(
                        enabled: abs(model.prefs.fontSize - 19) > 0.01,
                        help: t("अक्षरप्रमाणं १९ इति पुनःस्थापय", "Reset text size to 19")
                    ) {
                        model.prefs.fontSize = 19
                        model.savePrefs()
                    }
                    Spacer(minLength: 0)
                }
                Slider(value: $model.prefs.fontSize, in: 14...30, step: 1)
                    .onChange(of: model.prefs.fontSize) { model.savePrefs() }
            }

            VStack(alignment: .leading, spacing: 4) {
                HStack(spacing: 2) {
                    Text("\(t("पङ्क्त्यन्तरम्", "Line spacing")) : \(num(Int(model.prefs.lineSpacing)))")
                        .font(uiFont(12))
                        .foregroundColor(pal.muted)
                    resetGlyph(
                        enabled: abs(model.prefs.lineSpacing - 6) > 0.01,
                        help: t("पङ्क्त्यन्तरं ६ इति पुनःस्थापय", "Reset line spacing to 6")
                    ) {
                        model.prefs.lineSpacing = 6
                        model.savePrefs()
                    }
                    Spacer(minLength: 0)
                }
                Slider(value: $model.prefs.lineSpacing, in: 2...14, step: 1)
                    .onChange(of: model.prefs.lineSpacing) { model.savePrefs() }
            }
        }
        .padding(16)
        .frame(width: 340)
        .background(pal.card)
        .cornerRadius(14)
        .overlay(RoundedRectangle(cornerRadius: 14).stroke(pal.border, lineWidth: 1))
        .shadow(color: .black.opacity(0.25), radius: 16, y: 8)
    }

    func langBtn(_ language: UILanguage) -> some View {
        let active = model.prefs.lang == language
        return Button {
            model.setLanguage(language)
        } label: {
            Text(language.label).font(uiFont(12.5, weight: .semibold)).frame(maxWidth: .infinity)
        }
        .buttonStyle(PillButtonStyle(active: active, pal: pal, solid: active))
    }

    /// The clockwise reset circle Android's sheet shows beside a numeric value,
    /// dimmed when that value is already the default (2026-12-14).
    func resetGlyph(
        enabled: Bool,
        help: String,
        action: @escaping () -> Void
    ) -> some View {
        Button(action: action) {
            Image(systemName: "arrow.clockwise")
                .font(.system(size: 12, weight: .semibold))
                .foregroundColor(pal.muted)
                .frame(width: 20, height: 20)
                .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .disabled(!enabled)
        .opacity(enabled ? 1 : 0.35)
        .help(help)
    }

    /// One face of the page: the bundled serif, or the device's Devanagari.
    func faceBtn(_ label: String, on: Bool) -> some View {
        Button {
            model.setGranthaFont(label == t("ग्रन्थाक्षरम्", "Grantha serif"))
        } label: {
            Text(label).font(uiFont(12.5, weight: .semibold)).frame(maxWidth: .infinity)
        }
        .buttonStyle(PillButtonStyle(active: on, pal: pal, solid: on))
    }

    func themeBtn(_ label: String, _ mode: String) -> some View {
        let active = model.prefs.themeMode == mode
        return Button {
            model.prefs.themeMode = mode
            model.savePrefs()
        } label: {
            Text(label).font(uiFont(12.5, weight: .semibold)).frame(maxWidth: .infinity)
        }
        .buttonStyle(PillButtonStyle(active: active, pal: pal, solid: active))
    }
}

struct SearchSheetView: View {
    @EnvironmentObject var model: AppModel
    let pal: AppPalette
    let lang: UILanguage
    let onClose: () -> Void
    let onMinimize: () -> Void

    var body: some View {
        VStack(spacing: 10) {
            HStack(spacing: 8) {
                TextField(t("अन्वेषणम् — पदं वा वाक्यं लिखतु...", "Search — type a word or phrase…"), text: $model.searchQuery)
                    .textFieldStyle(.plain)
                    .font(uiFont(15))
                    .padding(.horizontal, 12)
                    .padding(.vertical, 8)
                    .background(pal.bg)
                    .cornerRadius(10)
                    .overlay(RoundedRectangle(cornerRadius: 10).stroke(pal.border, lineWidth: 1))
                    .onChange(of: model.searchQuery) { model.scheduleSearch() }

                if model.activeBook != nil {
                    Toggle(t("अस्मिन् ग्रन्थे", "This text only"), isOn: $model.searchCurrentBookOnly)
                        .font(uiFont(12))
                        .onChange(of: model.searchCurrentBookOnly) { model.runSearch() }
                }

                // Minimize keeps the search open as a small floating bar, so
                // the page can be read without losing the answer.
                Button { onMinimize() } label: {
                    Image(systemName: "minus.square")
                        .font(.system(size: 13, weight: .semibold))
                }
                .buttonStyle(PillButtonStyle(active: false, pal: pal))
                .help(t("संकोचय", "Minimize"))
                Button { onClose() } label: {
                    Text("✕").font(uiFont(14, weight: .bold))
                }
                .buttonStyle(PillButtonStyle(active: false, pal: pal))
                .help(t("पिदधातु", "Close"))
                // Escape closes the search, as the ✕ and the outside click do.
                .keyboardShortcut(.cancelAction)
            }

            HStack {
                Text(model.isSearching
                     ? t("अन्वेष्यते…", "Searching…")
                     : t("\(num(model.searchHits.count)) उद्धरणानि · \(num(model.searchVerseCount)) मन्त्रेषु (\(num(String(format: "%.2f", model.searchElapsedMs))) मिलिसेकण्ड्)",
                         "\(model.searchHits.count) matches · \(model.searchVerseCount) verses (\(String(format: "%.2f", model.searchElapsedMs)) ms)"))
                    .font(uiFont(12))
                    .foregroundColor(pal.muted)
                Spacer()
                Text(t("गन्तुं परिणामं स्पृशतु", "Select a result to open it"))
                    .font(uiFont(12))
                    .foregroundColor(pal.muted)
            }

            Divider().background(pal.border)

            ScrollView {
                LazyVStack(spacing: 8) {
                    ForEach(model.searchHits) { hit in
                        Button {
                            model.openBook(
                                hit.bookId,
                                chapter: hit.chapterNumber,
                                entryIndex: hit.entryIndex,
                                entryId: hit.entryId,
                                layerId: hit.layerId,
                                layer: hit.layerEn,
                                matchIndex: hit.matchIndex
                            )
                            onClose()
                        } label: {
                            VStack(alignment: .leading, spacing: 4) {
                                HStack {
                                    Text("\(hit.bookTitleSa) • \(hit.heading.isEmpty ? hit.entryId : hit.heading)")
                                        .font(devaFont(13, weight: .bold))
                                        .foregroundColor(pal.accent)
                                    Spacer()
                                    Text(SanskritFormat.formatDivisionItem(bookId: hit.bookId, collection: hit.collection, number: hit.chapterNumber, english: lang == .en))
                                        .font(uiFont(12))
                                        .foregroundColor(pal.muted)
                                }
                                HStack(alignment: .top, spacing: 8) {
                                    Text(hit.layerSa)
                                        .font(uiFont(10, weight: .semibold))
                                        .foregroundColor(pal.accent)
                                        .padding(.horizontal, 5)
                                        .padding(.vertical, 1)
                                        .background(pal.accentSoft)
                                        .cornerRadius(5)
                                    highlightedSnippet(hit.snippetText, query: model.searchQuery)
                                        .font(devaFont(14))
                                        .foregroundColor(pal.text)
                                }
                            }
                            .padding(12)
                            .frame(maxWidth: .infinity, alignment: .leading)
                            .background(pal.bg)
                            .cornerRadius(10)
                            .overlay(RoundedRectangle(cornerRadius: 10).stroke(pal.border, lineWidth: 1))
                        }
                        .buttonStyle(.plain)
                    }
                }
            }
        }
        .padding(16)
        .frame(width: 700, height: 520)
        .background(pal.card)
        .foregroundColor(pal.text)
    }

    /// Marked with the same code-unit match the search used, so what is bold
    /// here is exactly what was counted.
    func highlightedSnippet(_ raw: String, query: String) -> Text {
        let trimmed = query.trimmingCharacters(in: .whitespacesAndNewlines)
        if trimmed.isEmpty { return Text(raw) }
        let ns = raw as NSString
        let ranges = DevaSearch.ranges(in: raw, query: trimmed)
        if ranges.isEmpty { return Text(raw) }
        var result = Text("")
        var cursor = 0
        for found in ranges {
            if found.location > cursor {
                result = result + Text(ns.substring(with: NSRange(location: cursor, length: found.location - cursor)))
            }
            result = result + Text(ns.substring(with: found)).bold().foregroundColor(pal.accent)
            cursor = found.location + found.length
        }
        if cursor < ns.length {
            result = result + Text(ns.substring(from: cursor))
        }
        return result
    }
}

struct TourOverlay: View {
    @EnvironmentObject var model: AppModel
    @FocusState private var tourFocused: Bool
    let pal: AppPalette
    let step: Int
    let lang: UILanguage

    var alignment: Alignment {
        switch step {
        case 0, 3: return .topLeading
        case 1, 2, 4: return .topTrailing
        default: return .bottomLeading
        }
    }

    var edgePadding: EdgeInsets {
        switch step {
        case 0: return EdgeInsets(top: 72, leading: 260, bottom: 0, trailing: 0)
        case 1: return EdgeInsets(top: 56, leading: 0, bottom: 0, trailing: 185)
        case 2: return EdgeInsets(top: 56, leading: 0, bottom: 0, trailing: 16)
        case 3: return EdgeInsets(top: 280, leading: 268, bottom: 0, trailing: 0)
        case 4: return EdgeInsets(top: 56, leading: 0, bottom: 0, trailing: 260)
        default: return EdgeInsets(top: 0, leading: 260, bottom: 48, trailing: 0)
        }
    }

    var pointer: String {
        (step == 0 || step == 5) ? "← " : "↑ "
    }

    var body: some View {
        let steps = tourSteps()
        let info = steps[step]
        let isLast = step + 1 >= steps.count

        ZStack(alignment: alignment) {
            Color.black.opacity(0.42)
                .ignoresSafeArea()
                .contentShape(Rectangle())
                .onHover { inside in
                    if inside { NSCursor.arrow.set() }
                }
                .onTapGesture { model.nextTourStep() }

            VStack(alignment: .leading, spacing: 10) {
                HStack {
                    Text("\(pointer)\(num(step + 1)) / \(num(steps.count))")
                        .font(uiFont(13, weight: .bold))
                        .foregroundColor(pal.accent)
                    Spacer()
                    Button { model.skipTour() } label: {
                        Text(t("त्यजतु", "Skip")).font(uiFont(12.5, weight: .semibold))
                    }
                    .buttonStyle(PillButtonStyle(active: false, pal: pal))
                }

                Text(info.title)
                    .font(uiFont(19, weight: .bold))
                    .foregroundColor(pal.accent)

                Text(info.desc)
                    .font(uiFont(15))
                    .foregroundColor(pal.text)

                HStack {
                    if step > 0 {
                        Button { model.prevTourStep() } label: {
                            Text(t("← पूर्वम्", "← Back"))
                                .font(uiFont(13.5, weight: .bold))
                        }
                        .buttonStyle(PillButtonStyle(active: true, pal: pal, solid: true))
                    }
                    Spacer()
                    Button { model.nextTourStep() } label: {
                        Text(isLast ? t("समाप्तम् ✓", "Done ✓") : t("अग्रिमम् →", "Next →"))
                            .font(uiFont(13.5, weight: .bold))
                    }
                    .buttonStyle(PillButtonStyle(active: true, pal: pal, solid: true))
                }
            }
            .padding(20)
            .frame(width: 420)
            .background(pal.card)
            .cornerRadius(16)
            .overlay(RoundedRectangle(cornerRadius: 16).stroke(pal.accent, lineWidth: 2))
            .shadow(color: .black.opacity(0.35), radius: 20, y: 8)
            .contentShape(Rectangle())
            .onHover { inside in
                if inside { NSCursor.arrow.set() }
            }
            .padding(edgePadding)
        }
        .focusable()
        .focused($tourFocused)
        .onAppear { tourFocused = true }
        .onKeyPress(.leftArrow) {
            model.prevTourStep()
            return .handled
        }
        .onKeyPress(.rightArrow) {
            model.nextTourStep()
            return .handled
        }
        .onKeyPress(.escape) {
            model.skipTour()
            return .handled
        }
    }
}

struct NamasteIcon: View {
    var body: some View {
        Canvas { context, size in
            let sx = size.width / 24.0
            let sy = size.height / 24.0
            let p = { (x: CGFloat, y: CGFloat) in CGPoint(x: x * sx, y: y * sy) }

            var path = Path()
            // Left hand
            path.move(to: p(10.8, 3.2))
            path.addLine(to: p(10.8, 15.8))
            path.addLine(to: p(6.2, 17.8))
            path.addLine(to: p(4.4, 14.6))
            path.addLine(to: p(7.1, 12.8))
            path.addLine(to: p(9.1, 4.4))
            path.addCurve(to: p(10.8, 3.2), control1: p(9.3, 3.6), control2: p(10.0, 3.2))
            path.closeSubpath()

            path.move(to: p(4.4, 14.6))
            path.addLine(to: p(2.9, 15.6))
            path.addLine(to: p(4.9, 19.4))
            path.addLine(to: p(6.7, 18.4))

            // Right hand
            path.move(to: p(13.2, 3.2))
            path.addLine(to: p(13.2, 15.8))
            path.addLine(to: p(17.8, 17.8))
            path.addLine(to: p(19.6, 14.6))
            path.addLine(to: p(16.9, 12.8))
            path.addLine(to: p(14.9, 4.4))
            path.addCurve(to: p(13.2, 3.2), control1: p(14.7, 3.6), control2: p(14.0, 3.2))
            path.closeSubpath()

            path.move(to: p(19.6, 14.6))
            path.addLine(to: p(21.1, 15.6))
            path.addLine(to: p(19.1, 19.4))
            path.addLine(to: p(17.3, 18.4))

            context.stroke(
                path,
                with: .foreground,
                style: StrokeStyle(lineWidth: 1.65 * min(sx, sy), lineCap: .round, lineJoin: .round)
            )
        }
    }
}

struct PillButtonStyle: ButtonStyle {
    let active: Bool
    let pal: AppPalette
    var solid: Bool = false

    func makeBody(configuration: Configuration) -> some View {
        let view = configuration.label
            .padding(.horizontal, 11)
            .padding(.vertical, 6)
            .background(solid ? pal.accentFill : (active ? pal.accentSoft : pal.bg))
            .foregroundColor(solid ? .white : (active ? pal.accent : pal.text))
            .cornerRadius(8)
            .overlay(
                RoundedRectangle(cornerRadius: 8)
                    .stroke((solid || active) ? pal.accent : pal.border, lineWidth: 1)
            )
            .opacity(configuration.isPressed ? 0.8 : 1.0)
            .contentShape(Rectangle())
            .onHover { inside in
                if inside {
                    NSCursor.pointingHand.push()
                } else {
                    NSCursor.pop()
                }
            }

        if #available(macOS 14.0, *) {
            view.focusEffectDisabled()
        } else {
            view
        }
    }
}
