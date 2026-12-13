using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;

namespace AdvaitaGranthaaH.Core;

/// <summary>A single row in the reader's continuous, cross-chapter list:
/// the owning chapter number plus the entry record itself.</summary>
public sealed record FlatEntry(int ChapterNumber, EntryRecord Entry);

public sealed class AppState : INotifyPropertyChanged
{
    public AppDatabase Db { get; }

    public IReadOnlyList<BookSummary> Catalog { get; private set; }
    public IReadOnlyList<BookmarkItem> Bookmarks { get; private set; }
    public ReadingState? ReadingState { get; private set; }

    /// <summary>When the grantha was opened. A frame that reports the top of
    /// the page arrives in the first moments after it, before the scroll has
    /// landed, and it is not where reading is.</summary>
    private DateTime _openedAt = DateTime.MinValue;

    /// <summary>How far every book has been read, for the bars in the library.</summary>
    public Dictionary<string, BookProgress> BookProgress { get; private set; } = new();
    public UserPrefs Prefs { get; }

    private string _activeCollection = "prasthana";
    public string ActiveCollection
    {
        get => _activeCollection;
        set { if (_activeCollection != value) { _activeCollection = value; OnPropertyChanged(); } }
    }

    private string _libraryFilter = "";
    public string LibraryFilter
    {
        get => _libraryFilter;
        set { if (_libraryFilter != value) { _libraryFilter = value; OnPropertyChanged(); } }
    }

    private bool _showBookmarks;
    public bool ShowBookmarks
    {
        get => _showBookmarks;
        set { if (_showBookmarks != value) { _showBookmarks = value; OnPropertyChanged(); } }
    }

    private BookSummary? _activeBook;
    public BookSummary? ActiveBook
    {
        get => _activeBook;
        private set { if (_activeBook != value) { _activeBook = value; OnPropertyChanged(); } }
    }

    public IReadOnlyList<ChapterSummary> Chapters { get; private set; } = [];

    private int _activeChapterNum = 1;
    public int ActiveChapterNum
    {
        get => _activeChapterNum;
        private set { if (_activeChapterNum != value) { _activeChapterNum = value; OnPropertyChanged(); } }
    }

    public IReadOnlyList<string> Padas { get; private set; } = [];

    private string _activePada = "";
    public string ActivePada
    {
        get => _activePada;
        private set { if (_activePada != value) { _activePada = value; OnPropertyChanged(); } }
    }

    public IReadOnlyList<TocItem> Toc { get; private set; } = [];
    public IReadOnlyList<EntryRecord> Entries { get; private set; } = [];
    public IReadOnlyList<FlatEntry> FlatEntries { get; private set; } = [];

    private int _activeEntryIndex;
    public int ActiveEntryIndex
    {
        get => _activeEntryIndex;
        private set { if (_activeEntryIndex != value) { _activeEntryIndex = value; OnPropertyChanged(); } }
    }

    private bool _showToc = true;
    public bool ShowToc
    {
        get => _showToc;
        set { if (_showToc != value) { _showToc = value; OnPropertyChanged(); } }
    }

    private double _paneWidth = 280;
    /// <summary>How wide the contents pane is, dragged by the rule between it
    /// and the page. Kept for the session, as the page's place is.</summary>
    public double PaneWidth
    {
        get => _paneWidth;
        set { if (Math.Abs(_paneWidth - value) > 0.01) { _paneWidth = value; OnPropertyChanged(); } }
    }

    /// <summary>Keeps the pane within a width the page still has room beside:
    /// narrower than its boxes cannot be read, wider leaves too few words a
    /// line on a small screen.</summary>
    public void SetPaneWidth(double width) => PaneWidth = Math.Clamp(width, 200, 560);

    private bool _sideBySide = true;
    public bool SideBySide
    {
        get => _sideBySide;
        set { if (_sideBySide != value) { _sideBySide = value; OnPropertyChanged(); } }
    }

    private bool _showMoola = true;
    public bool ShowMoola
    {
        get => _showMoola;
        set { if (_showMoola != value) { _showMoola = value; OnPropertyChanged(); } }
    }

    private bool _showBhashya = true;
    public bool ShowBhashya
    {
        get => _showBhashya;
        set { if (_showBhashya != value) { _showBhashya = value; OnPropertyChanged(); } }
    }

    private bool _showTeeka = true;
    public bool ShowTeeka
    {
        get => _showTeeka;
        set { if (_showTeeka != value) { _showTeeka = value; OnPropertyChanged(); } }
    }

    private string _activeTeekaId = "";
    public string ActiveTeekaId
    {
        get => _activeTeekaId;
        set { if (_activeTeekaId != value) { _activeTeekaId = value; OnPropertyChanged(); } }
    }

    private string _searchQuery = "";
    public string SearchQuery
    {
        get => _searchQuery;
        set { if (_searchQuery != value) { _searchQuery = value; OnPropertyChanged(); } }
    }

    private bool _searchCurrentBookOnly;
    public bool SearchCurrentBookOnly
    {
        get => _searchCurrentBookOnly;
        set { if (_searchCurrentBookOnly != value) { _searchCurrentBookOnly = value; OnPropertyChanged(); } }
    }

    public double SearchElapsedMs { get; private set; }
    public IReadOnlyList<SearchHit> SearchHits { get; private set; } = [];

    private int? _tourStep;
    public int? TourStep
    {
        get => _tourStep;
        set { if (_tourStep != value) { _tourStep = value; OnPropertyChanged(); } }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<int>? ScrollToEntryRequested;

    public AppState(AppDatabase db)
    {
        Db = db;
        Prefs = db.GetPrefs();
        L.Set(L.FromPref(Prefs.UiLanguage));
        Catalog = db.GetCatalog();
        Bookmarks = db.GetBookmarks();
        ReadingState = db.GetReadingState();
        BookProgress = db.GetBookProgress();
        _tourStep = Prefs.TourCompleted ? null : 0;
    }

    public void SavePrefs() => Db.SavePrefs(Prefs);

    public UiLanguage Language => L.FromPref(Prefs.UiLanguage);

    /// <summary>Switches chrome language immediately, persists it, and lets every window rebuild.</summary>
    public void SetLanguage(UiLanguage language)
    {
        string raw = L.PrefValue(language);
        bool changed = L.Current != language || Prefs.UiLanguage != raw;
        Prefs.UiLanguage = raw;
        L.Set(language);
        if (!changed) return;
        SavePrefs();
        L.NotifyChanged();
    }

    public IReadOnlyList<BookSummary> GetFilteredBooks()
    {
        var q = LibraryFilter.Trim();
        if (!string.IsNullOrEmpty(q))
        {
            return Catalog.Where(b => b.TitleSa.Contains(q, StringComparison.Ordinal)).ToList();
        }
        return Catalog.Where(b => b.Collection == ActiveCollection).ToList();
    }

    public IReadOnlyList<TocItem> GetVisibleToc()
    {
        if (Padas.Count == 0 || string.IsNullOrEmpty(ActivePada))
        {
            return Toc;
        }
        return Toc.Where(t => t.SubSection == ActivePada || string.IsNullOrEmpty(t.SubSection)).ToList();
    }

    /// <summary>Opens a grantha at the verse it was left at, which is what a
    /// library card with a recorded place does.</summary>
    public void OpenBookAtEntry(string bookId, string? entryId, int? chapter = null)
    {
        OpenBook(bookId, chapter);
        if (string.IsNullOrEmpty(entryId)) return;
        for (int i = 0; i < FlatEntries.Count; i++)
        {
            if (FlatEntries[i].Entry.EntryId != entryId) continue;
            SelectFlatEntry(i);
            return;
        }
    }

    public void OpenBook(string bookId, int? chapter = null, int entryIndex = 0)
    {
        var book = Catalog.FirstOrDefault(b => b.Id == bookId);
        if (book is null) return;

        ActiveBook = book;
        _openedAt = DateTime.UtcNow;
        ShowBookmarks = false;
        Chapters = Db.GetChapters(bookId);
        ActiveTeekaId = book.TeekaOptions.FirstOrDefault()?.Id ?? "";
        LoadFlatEntries(bookId);
        int targetChap = chapter ?? Chapters.FirstOrDefault()?.Number ?? 1;
        LoadChapter(targetChap, entryIndex);
    }

    /// <summary>
    /// Loads every chapter's entries once into a single ordered list so the reader
    /// can render one continuous list across all chapters (smooth scrolling in both
    /// directions, with the next chapter following the last entry of the previous).
    /// </summary>
    private void LoadFlatEntries(string bookId)
    {
        var flat = new List<FlatEntry>();
        foreach (var chapter in Chapters)
        {
            foreach (var entry in Db.GetChapterEntries(bookId, chapter.Number))
            {
                flat.Add(new FlatEntry(chapter.Number, entry));
            }
        }
        FlatEntries = flat;
        OnPropertyChanged(nameof(FlatEntries));
    }

    /// <summary>
    /// Loads the active chapter's sidebar data (TOC, padas, entries) and marks the
    /// given entry active. Never raises a scroll request: callers that want to move
    /// the viewport use <see cref="SelectFlatEntry"/> or <see cref="LoadChapter"/>.
    /// </summary>
    private void SetActiveChapterData(int chapterNumber, int entryIndex)
    {
        ActiveChapterNum = chapterNumber;
        ActiveEntryIndex = entryIndex;
        Toc = Db.GetChapterToc(ActiveBook!.Id, chapterNumber);
        // The full entry text is already in memory; slice it rather than hitting
        // the database again on every chapter boundary crossed while scrolling.
        Entries = FlatEntries.Where(f => f.ChapterNumber == chapterNumber).Select(f => f.Entry).ToList();

        var seenPadas = new List<string>();
        foreach (var item in Toc)
        {
            if (!string.IsNullOrEmpty(item.SubSection) && !seenPadas.Contains(item.SubSection))
            {
                seenPadas.Add(item.SubSection);
            }
        }
        Padas = seenPadas;
        ActivePada = Toc.FirstOrDefault(t => t.EntryIndex == entryIndex)?.SubSection
            ?? seenPadas.FirstOrDefault()
            ?? "";

        OnPropertyChanged(nameof(Chapters));
        OnPropertyChanged(nameof(Padas));
        OnPropertyChanged(nameof(Toc));
        OnPropertyChanged(nameof(Entries));
    }

    public void LoadChapter(int chapterNumber, int entryIndex = 0)
    {
        if (ActiveBook is null) return;
        SetActiveChapterData(chapterNumber, entryIndex);

        var rs = new ReadingState(ActiveBook.Id, chapterNumber, entryIndex);
        Db.SaveReadingState(rs);
        ReadingState = rs;
        OnPropertyChanged(nameof(ReadingState));

        int flat = FlatIndexFor(chapterNumber, entryIndex);
        ScrollToEntryRequested?.Invoke(flat >= 0 ? flat : 0);
    }

    /// <summary>Flat index (position in <see cref="FlatEntries"/>) of an entry.</summary>
    public int FlatIndexFor(int chapterNumber, int entryIndex)
    {
        for (int i = 0; i < FlatEntries.Count; i++)
        {
            if (FlatEntries[i].ChapterNumber == chapterNumber && FlatEntries[i].Entry.EntryIndex == entryIndex)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>Flat index of the first entry of a chapter, or -1.</summary>
    public int FlatIndexOfChapter(int chapterNumber)
    {
        for (int i = 0; i < FlatEntries.Count; i++)
        {
            if (FlatEntries[i].ChapterNumber == chapterNumber) return i;
        }
        return -1;
    }

    /// <summary>Flat index of the currently active entry, or -1 if unknown.</summary>
    public int ActiveFlatIndex => FlatIndexFor(ActiveChapterNum, ActiveEntryIndex);

    /// <summary>Makes the flat row active (highlight + sidebar) and scrolls to it.</summary>
    public void SelectFlatEntry(int flatIndex)
    {
        if (flatIndex < 0 || flatIndex >= FlatEntries.Count) return;
        ApplyFlatRow(flatIndex);
        ScrollToEntryRequested?.Invoke(flatIndex);
    }

    private void ApplyFlatRow(int flatIndex)
    {
        if (ActiveBook is null || flatIndex < 0 || flatIndex >= FlatEntries.Count) return;
        var row = FlatEntries[flatIndex];

        if (ActiveChapterNum != row.ChapterNumber)
        {
            SetActiveChapterData(row.ChapterNumber, row.Entry.EntryIndex);
        }
        else
        {
            ActiveEntryIndex = row.Entry.EntryIndex;
            var pada = Toc.FirstOrDefault(t => t.EntryIndex == row.Entry.EntryIndex)?.SubSection;
            if (!string.IsNullOrEmpty(pada)) ActivePada = pada;
        }

        var rs = new ReadingState(ActiveBook.Id, ActiveChapterNum, ActiveEntryIndex);
        Db.SaveReadingState(rs);
        ReadingState = rs;
        OnPropertyChanged(nameof(ReadingState));
        // How far the book has been read, from the verse's place among its rows.
        // Where it stopped, in the grantha's own units and short enough for
        // one line: १ अ. · १ ब्र. · २ मं.
        var (chapterUnit, _) = SanskritFormat.DivisionTerms(ActiveBook.Id, ActiveBook.Collection);
        var label = SanskritFormat.PositionLabel(row.ChapterNumber, chapterUnit, row.Entry.Heading);
        SaveBookProgress(row.ChapterNumber, flatIndex, FlatEntries.Count, label, row.Entry.EntryId);
    }

    /// <summary>Writes how far the book has been read — the chapter and the
    /// whole percentage — so the library's bar and the card's line say where
    /// reading stopped without reopening the grantha.</summary>
    private void SaveBookProgress(int chapter, int flatIndex, int total, string label, string entryId)
    {
        if (ActiveBook is null) return;
        var percent = total == 0 ? 0 : ((flatIndex + 1) * 100) / total;
        Db.SaveBookProgress(ActiveBook.Id, chapter, percent, label, entryId);
        BookProgress = new Dictionary<string, BookProgress>(BookProgress)
        {
            [ActiveBook.Id] = new BookProgress
            {
                Chapter = chapter,
                Percent = percent,
                Heading = label,
                EntryId = entryId
            }
        };
        OnPropertyChanged(nameof(BookProgress));
    }

    /// <summary>Back-compat: resolves a chapter-local entry index to the flat path.</summary>
    public void SelectEntry(int idx)
    {
        int flat = FlatIndexFor(ActiveChapterNum, idx);
        if (flat >= 0) SelectFlatEntry(flat);
    }

    public void SelectPada(string pada)
    {
        ActivePada = pada;
        var first = Toc.FirstOrDefault(t => t.SubSection == pada);
        if (first is not null)
        {
            SelectFlatEntry(FlatIndexFor(ActiveChapterNum, first.EntryIndex));
        }
    }

    /// <summary>
    /// Called by the reader as the user scrolls: makes the flat row at the top of
    /// the viewport active (sidebar highlight + pada pill), refreshes the sidebar
    /// data when the scroll crosses into another chapter, and remembers the
    /// position. Unlike <see cref="SelectFlatEntry"/> it never raises
    /// <see cref="ScrollToEntryRequested"/>, so it follows the user instead of
    /// fighting them with a forced scroll.
    /// </summary>
    public void NoteVisibleFlatIndex(int flatIndex)
    {
        if (flatIndex < 0 || flatIndex >= FlatEntries.Count) return;
        if (ActiveBook is null) return;
        // Reports within the first moments of an open are from the top of a
        // page that has not scrolled yet, so they are not where reading is.
        if ((DateTime.UtcNow - _openedAt).TotalSeconds < 1.5) return;

        var row = FlatEntries[flatIndex];
        bool changed = false;

        if (ActiveChapterNum != row.ChapterNumber)
        {
            SetActiveChapterData(row.ChapterNumber, row.Entry.EntryIndex);
            changed = true;
        }
        else
        {
            if (ActiveEntryIndex != row.Entry.EntryIndex)
            {
                ActiveEntryIndex = row.Entry.EntryIndex;
                changed = true;
            }

            var pada = Toc.FirstOrDefault(t => t.EntryIndex == row.Entry.EntryIndex)?.SubSection;
            if (!string.IsNullOrEmpty(pada) && ActivePada != pada)
            {
                ActivePada = pada;
                changed = true;
            }
        }

        if (!changed) return;

        var rs = new ReadingState(ActiveBook.Id, ActiveChapterNum, ActiveEntryIndex);
        Db.SaveReadingState(rs);
        ReadingState = rs;
        OnPropertyChanged(nameof(ReadingState));
    }

    public bool HasNextChapter()
    {
        int idx = FindChapterIndex(ActiveChapterNum);
        return idx >= 0 && idx + 1 < Chapters.Count;
    }

    public bool HasPrevChapter()
    {
        int idx = FindChapterIndex(ActiveChapterNum);
        return idx > 0;
    }

    public int? NextChapterNumber()
    {
        int idx = FindChapterIndex(ActiveChapterNum);
        return (idx >= 0 && idx + 1 < Chapters.Count) ? Chapters[idx + 1].Number : null;
    }

    public int? PrevChapterNumber()
    {
        int idx = FindChapterIndex(ActiveChapterNum);
        return idx > 0 ? Chapters[idx - 1].Number : null;
    }

    private int FindChapterIndex(int chapterNumber)
    {
        for (int i = 0; i < Chapters.Count; i++)
        {
            if (Chapters[i].Number == chapterNumber) return i;
        }
        return -1;
    }

    // --- Flat navigation (one continuous list across all chapters) ---

    public bool HasPrevEntry(int flatIndex) => flatIndex > 0;

    public void JumpToPrevEntry(int flatIndex)
    {
        if (flatIndex > 0) SelectFlatEntry(flatIndex - 1);
    }

    public int? PrevAdhikaranaIndex(int flatIndex)
    {
        if (flatIndex <= 0 || flatIndex >= FlatEntries.Count) return null;
        var curAdh = FlatEntries[flatIndex].Entry.Adhikarana;
        for (int i = flatIndex - 1; i >= 0; i--)
        {
            var adh = FlatEntries[i].Entry.Adhikarana;
            if (!string.IsNullOrEmpty(adh) && adh != curAdh)
            {
                int start = i;
                while (start > 0 && FlatEntries[start - 1].Entry.Adhikarana == adh)
                {
                    start--;
                }
                return start;
            }
        }
        return null;
    }

    public bool HasPrevAdhikarana(int flatIndex) => PrevAdhikaranaIndex(flatIndex) is not null;

    public void JumpToPrevAdhikarana(int flatIndex)
    {
        if (PrevAdhikaranaIndex(flatIndex) is int prevIdx) SelectFlatEntry(prevIdx);
    }

    public bool HasNextEntry(int flatIndex) => flatIndex >= 0 && flatIndex + 1 < FlatEntries.Count;

    public void JumpToNextEntry(int flatIndex)
    {
        if (flatIndex + 1 < FlatEntries.Count) SelectFlatEntry(flatIndex + 1);
    }

    public int? NextAdhikaranaIndex(int flatIndex)
    {
        if (flatIndex < 0 || flatIndex >= FlatEntries.Count) return null;
        var curAdh = FlatEntries[flatIndex].Entry.Adhikarana;
        for (int i = flatIndex + 1; i < FlatEntries.Count; i++)
        {
            var adh = FlatEntries[i].Entry.Adhikarana;
            if (!string.IsNullOrEmpty(adh) && adh != curAdh) return i;
        }
        return null;
    }

    public bool HasNextAdhikarana(int flatIndex) => NextAdhikaranaIndex(flatIndex) is not null;

    public void JumpToNextAdhikarana(int flatIndex)
    {
        if (NextAdhikaranaIndex(flatIndex) is int nextIdx) SelectFlatEntry(nextIdx);
    }

    public bool HasNextSection()
    {
        int curIdx = IndexOfPada(ActivePada);
        if (curIdx >= 0 && curIdx + 1 < Padas.Count) return true;
        return HasNextChapter();
    }

    public bool HasPrevSection()
    {
        int curIdx = IndexOfPada(ActivePada);
        if (curIdx > 0) return true;
        return HasPrevChapter();
    }

    public void JumpToNextSection()
    {
        int curIdx = IndexOfPada(ActivePada);
        if (curIdx >= 0 && curIdx + 1 < Padas.Count)
        {
            var nextPada = Padas[curIdx + 1];
            int localIdx = Toc.FirstOrDefault(t => t.SubSection == nextPada)?.EntryIndex ?? 0;
            SelectFlatEntry(FlatIndexFor(ActiveChapterNum, localIdx));
        }
        else if (NextChapterNumber() is int nextChap)
        {
            SelectFlatEntry(FlatIndexOfChapter(nextChap));
        }
    }

    public void JumpToPrevSection()
    {
        int curIdx = IndexOfPada(ActivePada);
        if (curIdx > 0)
        {
            var prevPada = Padas[curIdx - 1];
            int localIdx = Toc.FirstOrDefault(t => t.SubSection == prevPada)?.EntryIndex ?? 0;
            SelectFlatEntry(FlatIndexFor(ActiveChapterNum, localIdx));
        }
        else if (PrevChapterNumber() is int prevChap)
        {
            SelectFlatEntry(FlatIndexOfChapter(prevChap));
        }
    }

    private int IndexOfPada(string pada)
    {
        for (int i = 0; i < Padas.Count; i++)
        {
            if (Padas[i] == pada) return i;
        }
        return -1;
    }

    public void CloseBookToLibrary()
    {
        ActiveBook = null;
        Entries = [];
        Toc = [];
        Padas = [];
        Chapters = [];
        FlatEntries = [];
        OnPropertyChanged(nameof(FlatEntries));
    }

    public void RunSearch()
    {
        var q = SearchQuery.Trim();
        if (string.IsNullOrEmpty(q))
        {
            SearchHits = [];
            SearchElapsedMs = 0;
            OnPropertyChanged(nameof(SearchHits));
            OnPropertyChanged(nameof(SearchElapsedMs));
            return;
        }

        string? filter = (SearchCurrentBookOnly && ActiveBook is not null) ? ActiveBook.Id : null;
        var (ms, hits) = Db.SearchCorpus(q, filter, 40);
        SearchElapsedMs = ms;
        SearchHits = hits;
        OnPropertyChanged(nameof(SearchHits));
        OnPropertyChanged(nameof(SearchElapsedMs));
    }

    public bool IsBookmarked(EntryRecord entry) => IsBookmarked(ActiveChapterNum, entry);

    public bool IsBookmarked(int chapterNumber, EntryRecord entry)
    {
        if (ActiveBook is null) return false;
        return Bookmarks.Any(b => b.BookId == ActiveBook.Id && b.ChapterNumber == chapterNumber && b.EntryIndex == entry.EntryIndex);
    }

    public bool ToggleBookmark(EntryRecord entry) => ToggleBookmark(ActiveChapterNum, entry);

    public bool ToggleBookmark(int chapterNumber, EntryRecord entry)
    {
        if (ActiveBook is null) return false;
        var moolaFlat = entry.Moola.Replace('\n', ' ');
        var preview = moolaFlat.Length > 80 ? moolaFlat[..80] : moolaFlat;
        var item = new BookmarkItem(
            BookId: ActiveBook.Id,
            BookTitleSa: ActiveBook.TitleSa,
            Collection: ActiveBook.Collection,
            ChapterNumber: chapterNumber,
            EntryIndex: entry.EntryIndex,
            EntryId: entry.EntryId,
            Heading: entry.Heading,
            MoolaPreview: preview
        );
        bool added = Db.ToggleBookmark(item);
        Bookmarks = Db.GetBookmarks();
        OnPropertyChanged(nameof(Bookmarks));
        return added;
    }

    public string FormatCitationText(EntryRecord entry)
    {
        if (ActiveBook is null) return "";
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(entry.Moola)) parts.Add(entry.Moola);
        if (ShowBhashya && !string.IsNullOrEmpty(entry.Bhashya))
        {
            parts.Add($"॥ {ActiveBook.ProseLabelSa} ॥\n{entry.Bhashya}");
        }
        var tk = entry.Teekas.TryGetValue(ActiveTeekaId, out var val) ? val : entry.Teeka;
        var tkName = ActiveBook.TeekaOptions.FirstOrDefault(o => o.Id == ActiveTeekaId)?.NameSa ?? L.T("टीका", "Teeka");
        if (ShowTeeka && !string.IsNullOrEmpty(tk))
        {
            parts.Add($"॥ {tkName} ॥\n{tk}");
        }
        parts.Add($"— {ActiveBook.TitleSa} ({entry.EntryId})");
        return string.Join("\n\n", parts);
    }

    public void PrevTourStep()
    {
        if (TourStep is int s && s > 0)
        {
            TourStep = s - 1;
        }
    }

    public void NextTourStep()
    {
        if (TourStep is not int s) return;
        if (s + 1 >= 6)
        {
            TourStep = null;
            Prefs.TourCompleted = true;
            SavePrefs();
        }
        else
        {
            TourStep = s + 1;
        }
    }

    public void SkipTour()
    {
        TourStep = null;
        Prefs.TourCompleted = true;
        SavePrefs();
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
