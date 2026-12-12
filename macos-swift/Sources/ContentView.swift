import SwiftUI
import AppKit

private let websiteURL = URL(string: "https://advaita-granthaah.github.io/")!
private let githubURL = URL(string: "https://github.com/GranthaSangraha/Advaita-GranthaaH")!

private let collectionIDs: [String] = ["prasthana", "prakarana", "stotra", "shishya"]

/// Coordinate space of the reader's scrolling viewport (origin = top-left of
/// the visible area, so a card frame's minY turns negative as the user scrolls).
private let readerScrollSpace = "readerScrollViewport"

/// Reports each rendered `EntryCardView`'s frame in the reader viewport so the
/// reader can follow the scroll position (and the sidebar can follow it too).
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
                            .onTapGesture { model.showSearchSheet = false }
                        SearchSheetView(
                            pal: pal,
                            lang: model.prefs.lang,
                            onClose: {
                                model.showSearchSheet = false
                                model.searchMinimized = false
                            },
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
            Button {
                model.showSearchSheet = false
                model.searchMinimized = false
            } label: {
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
    var lastTopFlatIndex: Int = -1
    /// Ignore frame reports for a short moment after a programmatic scroll
    /// (book open, resume, sidebar jump) so it can't be mistaken for the user
    /// scrolling.
    var suppressFrames = false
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

    /// Ignore the frames produced by a programmatic scroll for a short moment,
    /// so a jump is never reported as the user scrolling.
    private func suppressScrollFollowing() {
        tracker.lastTopFlatIndex = -1
        tracker.suppressFrames = true
        // Long enough to cover every step of the jump: a report from the top
        // of the page while it is still on its way would otherwise be taken
        // for the place the reader stopped, and the card would forget it.
        DispatchQueue.main.asyncAfter(deadline: .now() + 1.4) {
            tracker.suppressFrames = false
        }
    }

    /// Open the page at the place its grantha was left at.
    ///
    /// The place is set on the page's own scroll position — twice, with a nil
    /// in between, because a position set to the value it already holds need
    /// not move anything. It is set again a moment later, after the lazy list
    /// has laid its verses out, since that is when the first one is undone.
    private func jumpToScrollPosition(_ proxy: ScrollViewProxy) {
        guard let target = model.scrollTargetIndex ?? model.lastScrollRequest else {
            return
        }
        suppressScrollFollowing()
        for delay in [0.0, 0.25, 0.7] {
            DispatchQueue.main.asyncAfter(deadline: .now() + delay) {
                proxy.scrollTo(target, anchor: .top)
            }
        }
        // The place is written back after the jump: the frame at the top was
        // reported before it, and that report is what would otherwise stand.
        DispatchQueue.main.asyncAfter(deadline: .now() + 1.2) {
            model.recordPlace(target)
        }
    }

    /// Bring the piece a search hit was found in to the middle of the page, so
    /// the marked word is on the screen the moment the verse opens.
    ///
    /// The verses are drawn in a lazy list and the pieces inside a verse are
    /// only built once that verse is on the page, so the anchor does not exist
    /// yet at the instant a hit is opened. The jump is therefore asked for a
    /// few times, a moment apart: the attempts that find no anchor move
    /// nothing, and the one that finds it lands. Asking for the same anchor
    /// again afterwards moves nothing either, so the page stays where it is.
    private func scrollToMatch(_ proxy: ScrollViewProxy) {
        for delay in [0.05, 0.25, 0.6] {
            DispatchQueue.main.asyncAfter(deadline: .now() + delay) {
                guard let id = model.hitChunkId else { return }
                suppressScrollFollowing()
                withAnimation(.easeInOut(duration: 0.18)) {
                    proxy.scrollTo(id, anchor: UnitPoint(x: 0.5, y: model.hitChunkFraction))
                }
            }
        }
    }

    /// Analyse the frames reported by the visible entry cards: highlight the row
    /// at the top edge of the viewport and let the sidebar follow it. There is no
    /// edge / threshold auto-advance — the next chapter simply follows below.
    private func handleEntryFrames(_ frames: [Int: CGRect]) {
        guard !tracker.suppressFrames, !frames.isEmpty else { return }
        let ordered = frames.sorted { $0.value.minY < $1.value.minY }
        guard let first = ordered.first else { return }

        // Highlight the row at the top edge of the viewport (throttled to
        // changes only, and never re-entrantly from within the same frame).
        let top = ordered.first(where: { $0.value.maxY > 1 }) ?? first
        if top.key != tracker.lastTopFlatIndex {
            tracker.lastTopFlatIndex = top.key
            DispatchQueue.main.async { model.noteVisibleFlatIndex(top.key) }
        }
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
                // Left TOC Pane with Chapter + Pada + Adhikarana + Sutra/Mantra
                if model.showToc {
                    VStack(alignment: .leading, spacing: 8) {
                        Text(t("विषयसूची", "Contents"))
                            .font(uiFont(13, weight: .bold))
                            .foregroundColor(pal.accent)

                        // Chapter Pills
                        ScrollView(.horizontal, showsIndicators: false) {
                            HStack(spacing: 6) {
                                ForEach(model.chapters) { ch in
                                    let active = ch.number == model.activeChapterNum
                                    Button {
                                        model.selectChapter(ch.number)
                                    } label: {
                                        Text(num(ch.number))
                                            .font(uiFont(13, weight: .bold))
                                            .padding(.horizontal, 10)
                                            .padding(.vertical, 4)
                                            .background(active ? pal.accentSoft : pal.bg)
                                            .foregroundColor(active ? pal.accent : pal.muted)
                                            .cornerRadius(6)
                                            .overlay(
                                                RoundedRectangle(cornerRadius: 6)
                                                    .stroke(active ? pal.accent : pal.border, lineWidth: 1)
                                            )
                                    }
                                    .buttonStyle(.plain)
                                }
                            }
                        }

                        // Pada / Sub-section Pills (e.g. Brahma Sutras)
                        if model.padas.count > 1 {
                            ScrollView(.horizontal, showsIndicators: false) {
                                HStack(spacing: 6) {
                                    ForEach(model.padas, id: \.self) { pada in
                                        let active = pada == model.activePada
                                        Button {
                                            model.selectPada(pada)
                                        } label: {
                                            Text(pada)
                                                .font(devaFont(11.5, weight: .semibold))
                                                .padding(.horizontal, 9)
                                                .padding(.vertical, 4)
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
                            }
                        }

                        Divider().background(pal.border)

                        // Adhikarana + Sutra/Mantra List
                        ScrollView {
                            LazyVStack(spacing: 6) {
                                ForEach(visibleToc) { item in
                                    let active = item.entryIndex == model.activeEntryIndex
                                    Button {
                                        if let fi = model.flatIndexOfEntry(chapterNumber: model.activeChapterNum, entryIndex: item.entryIndex) {
                                            model.selectFlatEntry(fi)
                                        }
                                    } label: {
                                        VStack(alignment: .leading, spacing: 2) {
                                            if !item.adhikarana.isEmpty {
                                                Text(item.adhikarana)
                                                    .font(devaFont(11.5, weight: .bold))
                                                    .foregroundColor(pal.accent)
                                            }
                                            Text(item.heading.isEmpty ? item.entryId : item.heading)
                                                .font(devaFont(13.5, weight: .semibold))
                                                .foregroundColor(pal.text)
                                            if !item.moolaPreview.isEmpty {
                                                Text(item.moolaPreview)
                                                    .font(devaFont(12))
                                                    .foregroundColor(pal.muted)
                                                    .lineLimit(1)
                                            }
                                        }
                                        .padding(9)
                                        .frame(maxWidth: .infinity, alignment: .leading)
                                        .background(active ? pal.accentSoft : pal.bg)
                                        .cornerRadius(8)
                                        .overlay(
                                            RoundedRectangle(cornerRadius: 8)
                                                .stroke(active ? pal.accent : pal.border, lineWidth: 1)
                                        )
                                    }
                                    .buttonStyle(.plain)
                                }
                            }
                        }
                    }
                    .padding(10)
                    .frame(width: 280)
                    .background(pal.card)
                    .overlay(Rectangle().frame(width: 1).foregroundColor(pal.border), alignment: .trailing)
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

                    ScrollViewReader { proxy in
                        let currentBookmarks = bookmarkedKeys
                        ScrollView {
                            LazyVStack(spacing: 16) {
                                ForEach(Array(model.flatEntries.enumerated()), id: \.offset) { flatIndex, row in
                                    let entry = row.entry
                                    Group {
                                        // Chapter header, only at the first row of a chapter.
                                        if flatIndex == 0 || model.flatEntries[flatIndex - 1].chapterNumber != row.chapterNumber {
                                            chapterHeaderRow(book: book, chapterNumber: row.chapterNumber)
                                        }

                                        EntryCardView(
                                            entry: entry,
                                            book: book,
                                            pal: pal,
                                            lang: lang,
                                            isActive: row.chapterNumber == model.activeChapterNum && entry.entryIndex == model.activeEntryIndex,
                                            isBookmarked: currentBookmarks.contains("\(row.chapterNumber)-\(entry.entryIndex)"),
                                            showMoola: model.showMoola,
                                            showBhashya: model.showBhashya,
                                            showTeeka: model.showTeeka,
                                            sideBySide: model.sideBySide,
                                            activeTeekaId: model.activeTeekaId,
                                            fontSize: model.prefs.fontSize,
                                            lineSpacing: model.prefs.lineSpacing,
                                            hasPrevAdh: model.hasPrevAdhikarana(flatIndex: flatIndex),
                                            hasNextAdh: model.hasNextAdhikarana(flatIndex: flatIndex),
                                            hasPrevEntry: model.hasPrevEntry(flatIndex: flatIndex),
                                            hasNextEntry: model.hasNextEntry(flatIndex: flatIndex),
                                            onPrevAdh: { model.jumpToPrevAdhikarana(flatIndex: flatIndex) },
                                            onNextAdh: { model.jumpToNextAdhikarana(flatIndex: flatIndex) },
                                            onPrevEntry: { model.jumpToPrevEntry(flatIndex: flatIndex) },
                                            onNextEntry: { model.jumpToNextEntry(flatIndex: flatIndex) },
                                            onCopy: { model.copyWithCitation(entry) },
                                            onToggleBookmark: { model.toggleBookmark(for: entry, chapterNumber: row.chapterNumber) }
                                        )
                                        .background(
                                            GeometryReader { geo in
                                                Color.clear.preference(
                                                    key: ReaderEntryFramesKey.self,
                                                    value: [flatIndex: geo.frame(in: .named(readerScrollSpace))]
                                                )
                                            }
                                        )
                                    }
                                    .id(flatIndex)
                                }
                            }
                            .padding(20)
                            .frame(maxWidth: .infinity)
                        }
                        .coordinateSpace(name: readerScrollSpace)
                        .onPreferenceChange(ReaderEntryFramesKey.self) { frames in
                            handleEntryFrames(frames)
                        }
                        .onChange(of: model.hitScrollToken) { _ in
                            scrollToMatch(proxy)
                        }
                        .onChange(of: model.scrollRequestToken) { _ in
                            // The count changes with every jump, so opening
                            // the verse the page already shows moves it again.
                            jumpToScrollPosition(proxy)
                        }
                        .onChange(of: model.flatEntries) { _ in
                            // A new book replaced the content: open at its
                            // saved place without reporting it as a scroll.
                            jumpToScrollPosition(proxy)
                        }
                        .onAppear {
                            jumpToScrollPosition(proxy)
                            // A hit opened from the library search is opened
                            // before this page exists, so the change that says
                            // "jump" has already gone by: the jump is made
                            // here as well. It moves nothing when no hit was
                            // opened.
                            scrollToMatch(proxy)
                        }
                    }

                    // Fixed reader footer (steps through padas/sections first,
                    // then chapters) — always visible below the flat reader.
                    HStack {
                        if model.hasPrevSection() {
                            Button { model.jumpToPrevSection() } label: {
                                Text(model.padas.count > 1
                                     ? (book.id == "brahmasutra" ? t("← पूर्वः पादः", "← Previous pada") : t("← पूर्वः विभागः", "← Previous section"))
                                     : t("← पूर्वः", "← Previous"))
                                    .font(uiFont(13, weight: .bold))
                            }
                            .buttonStyle(PillButtonStyle(active: false, pal: pal))
                        }
                        Spacer()
                        if model.hasNextSection() {
                            Button { model.jumpToNextSection() } label: {
                                Text(model.padas.count > 1
                                     ? (book.id == "brahmasutra" ? t("अग्रिमः पादः →", "Next pada →") : t("अग्रिमः विभागः →", "Next section →"))
                                     : t("अग्रिमः →", "Next →"))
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

struct EntryCardView: View {
    @EnvironmentObject var model: AppModel
    let entry: EntryRecord
    let book: BookSummary
    let pal: AppPalette
    let lang: UILanguage
    let isActive: Bool
    let isBookmarked: Bool
    let showMoola: Bool
    let showBhashya: Bool
    let showTeeka: Bool
    let sideBySide: Bool
    let activeTeekaId: String
    let fontSize: CGFloat
    let lineSpacing: CGFloat
    let hasPrevAdh: Bool
    let hasNextAdh: Bool
    let hasPrevEntry: Bool
    let hasNextEntry: Bool
    let onPrevAdh: () -> Void
    let onNextAdh: () -> Void
    let onPrevEntry: () -> Void
    let onNextEntry: () -> Void
    let onCopy: () -> Void
    let onToggleBookmark: () -> Void

    var teekaText: String {
        entry.teekas[activeTeekaId] ?? entry.teeka
    }

    var teekaName: String {
        book.teekaOptions.first(where: { $0.id == activeTeekaId })?.nameSa ?? t("टीका", "Teeka")
    }

    var body: some View {
        let showBh = showBhashya && !entry.bhashya.isEmpty
        let showTk = showTeeka && !teekaText.isEmpty

        VStack(alignment: .leading, spacing: 12) {
            // Card Header
            HStack(spacing: 6) {
                if !entry.adhikarana.isEmpty {
                    HStack(spacing: 4) {
                        Text(entry.adhikarana)
                            .font(devaFont(12, weight: .bold))
                            .foregroundColor(pal.accent)
                        if hasPrevAdh {
                            Button(action: onPrevAdh) {
                                Text("↑")
                                    .font(devaFont(12, weight: .bold))
                                    .foregroundColor(pal.accent)
                            }
                            .buttonStyle(.plain)
                        }
                        if hasNextAdh {
                            Button(action: onNextAdh) {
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
                    Text(entry.heading.isEmpty ? entry.entryId : entry.heading)
                        .font(devaFont(13, weight: .bold))
                        .foregroundColor(pal.accent)
                    if hasPrevEntry {
                        Button(action: onPrevEntry) {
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
                    if hasNextEntry {
                        Button(action: onNextEntry) {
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
                Button(action: onCopy) {
                    HStack(spacing: 5) {
                        Image(systemName: "doc.on.doc")
                            .font(.system(size: 10.5, weight: .semibold))
                        Text(t("प्रतिलिपिः", "Copy"))
                            .font(uiFont(12, weight: .semibold))
                    }
                }
                .buttonStyle(PillButtonStyle(active: false, pal: pal))
                .help(t("उद्धरणसहितं प्रतिलिपिं करोतु", "Copy with citation"))

                Button(action: onToggleBookmark) {
                    Text(isBookmarked ? "★" : "☆").font(devaFont(14, weight: .bold))
                }
                .buttonStyle(PillButtonStyle(active: isBookmarked, pal: pal))
            }

            if showMoola && !entry.moola.isEmpty {
                marked(entry.moola, query: model.searchQuery, pal: pal)
                    .font(devaFont(fontSize * 1.15, weight: .semibold))
                    .lineSpacing(lineSpacing)
                    .textSelection(.enabled)
                    .padding(.bottom, 10)
                Divider().background(pal.border)
            }

            if sideBySide && showBh && showTk {
                HStack(alignment: .top, spacing: 14) {
                    bhashyaBox
                    teekaBox
                }
            } else {
                if showBh { bhashyaBox }
                if showTk { teekaBox }
            }
        }
        .padding(20)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(pal.card)
        .cornerRadius(16)
        .overlay(
            RoundedRectangle(cornerRadius: 16)
                .stroke(isActive ? pal.accent : pal.border, lineWidth: isActive ? 2 : 1)
        )
    }

    var bhashyaBox: some View {
        VStack(alignment: .leading, spacing: 6) {
            Text("॥ \(book.proseLabelSa) ॥")
                .font(devaFont(13, weight: .bold))
                .foregroundColor(pal.accent)
            ChunkedDevaText(
                text: entry.bhashya,
                entryId: entry.entryId,
                fontSize: fontSize,
                lineSpacing: lineSpacing,
                pal: pal
            )
        }
        .padding(14)
        .frame(maxWidth: .infinity, alignment: .topLeading)
        .background(pal.bhashyaBg)
        .cornerRadius(12)
        .overlay(RoundedRectangle(cornerRadius: 12).stroke(pal.accent.opacity(0.6), lineWidth: 1))
    }

    var teekaBox: some View {
        VStack(alignment: .leading, spacing: 6) {
            Text("॥ \(teekaName) ॥")
                .font(devaFont(13, weight: .bold))
                .foregroundColor(pal.accent)
            ChunkedDevaText(
                text: teekaText,
                entryId: entry.entryId,
                fontSize: fontSize,
                lineSpacing: lineSpacing,
                pal: pal
            )
        }
        .padding(14)
        .frame(maxWidth: .infinity, alignment: .topLeading)
        .background(pal.bg)
        .cornerRadius(12)
        .overlay(RoundedRectangle(cornerRadius: 12).stroke(pal.border, lineWidth: 1))
    }
}

/// Renders long Devanagari prose in bounded-length paragraphs so SwiftUI/CoreText
/// never hits the long-Text Indic glyph-shaping/ligature breakdown.
/// The text with the word searched for marked as a highlighter marks paper:
/// bright yellow behind it, dark ink on it, so it is found at a glance.
func marked(_ raw: String, query: String, pal: AppPalette) -> Text {
    let trimmed = query.trimmingCharacters(in: .whitespacesAndNewlines)
    if trimmed.count < 2 { return Text(raw) }
    let ns = raw as NSString
    let ranges = DevaSearch.ranges(in: raw, query: trimmed)
    if ranges.isEmpty { return Text(raw) }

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

struct ChunkedDevaText: View {
    @EnvironmentObject var model: AppModel
    let text: String
    let entryId: String
    let fontSize: CGFloat
    let lineSpacing: CGFloat
    let pal: AppPalette

    /// The pieces this text is drawn in, cut by `DevaChunks` so the piece a
    /// search hit is opened on is the same one the search found it in.
    private var chunks: [(paragraph: Int, text: String)] { DevaChunks.split(text) }

    var body: some View {
        VStack(alignment: .leading, spacing: lineSpacing + 6) {
            ForEach(Array(chunks.enumerated()), id: \.offset) { index, chunk in
                marked(chunk.text, query: model.searchQuery, pal: pal)
                    .font(devaFont(fontSize))
                    .lineSpacing(lineSpacing)
                    .textSelection(.enabled)
                    .id("hit-\(entryId)-\(index)")
                    // The verse that was opened reports the piece its match is
                    // in, and the page scrolls to it.
                    .onAppear {
                        guard model.openHitEntryId == entryId else { return }
                        guard model.searchQuery.trimmingCharacters(in: .whitespacesAndNewlines).count >= 2 else { return }
                        guard !DevaSearch.ranges(in: chunk.text, query: model.searchQuery).isEmpty else { return }
                        // The model names the piece when the hit is opened; this
                        // is only the fallback for when it could not.
                        guard model.hitChunkId == nil else { return }
                        model.hitChunkId = "hit-\(entryId)-\(index)"
                        model.hitScrollToken += 1
                    }
            }
        }
    }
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
                    Text("\(t("पत्रोष्णता", "Sepia warmth")) : \(num(Int(model.prefs.sepiaWarmth * 100)))%")
                        .font(uiFont(12))
                        .foregroundColor(pal.muted)
                    Slider(value: $model.prefs.sepiaWarmth, in: 0...1, step: 0.05)
                        .onChange(of: model.prefs.sepiaWarmth) { _ in model.savePrefs() }
                }
            }

            VStack(alignment: .leading, spacing: 4) {
                Text("\(t("अक्षरप्रमाणम्", "Text size")) : \(num(Int(model.prefs.fontSize)))")
                    .font(uiFont(12))
                    .foregroundColor(pal.muted)
                Slider(value: $model.prefs.fontSize, in: 14...30, step: 1)
                    .onChange(of: model.prefs.fontSize) { _ in model.savePrefs() }
            }

            VStack(alignment: .leading, spacing: 4) {
                Text("\(t("पङ्क्त्यन्तरम्", "Line spacing")) : \(num(Int(model.prefs.lineSpacing)))")
                    .font(uiFont(12))
                    .foregroundColor(pal.muted)
                Slider(value: $model.prefs.lineSpacing, in: 2...14, step: 1)
                    .onChange(of: model.prefs.lineSpacing) { _ in model.savePrefs() }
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
                    .onChange(of: model.searchQuery) { _ in model.scheduleSearch() }

                if model.activeBook != nil {
                    Toggle(t("अस्मिन् ग्रन्थे", "This text only"), isOn: $model.searchCurrentBookOnly)
                        .font(uiFont(12))
                        .onChange(of: model.searchCurrentBookOnly) { _ in model.runSearch() }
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
                            model.openHitSnippet = hit.snippetText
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
