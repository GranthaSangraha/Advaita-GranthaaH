using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using AdvaitaGranthaaH.Core;

namespace AdvaitaGranthaaH.Wpf;

public partial class MainWindow : Window
{
    private const string WebsiteUrl = "https://advaita-granthaah.github.io/";
    private const string GitHubUrl = "https://github.com/GranthaSangraha/Advaita-GranthaaH";
    private const string ShankaraAuthor = "श्रीशङ्करभगवत्पूज्यपादाः";

    private static readonly string[] CollectionIds = ["prasthana", "prakarana", "stotra", "shishya"];

    private static (string Title, string Desc)[] TourSteps() =>
    [
        (L.T("चत्वारः ग्रन्थवर्गाः", "Four collections"),
         L.T("वामपार्श्वे प्रस्थानत्रयी, प्रकरणग्रन्थाः, स्तोत्राणि, शिष्यग्रन्थाः च इति चत्वारः वर्गाः सन्ति ।",
             "The left sidebar holds the four collections: Prasthanatrayi, Prakarana Granthas, Stotras and Disciple Works.")),
        (L.T("समग्रग्रन्थान्वेषणम्", "Search every text"),
         L.T("उपरि 'अन्वेषणम्' द्वारा ४० ग्रन्थेषु भाष्य-टीकासहितं द्रुतम् अन्वेषणं कर्तुं शक्यते ।",
             "Use Search at the top to search all 40 texts, including bhashya and teeka, instantly.")),
        (L.T("वर्णः अक्षरविन्यासश्च", "Appearance and text"),
         L.T("‘अआ’ नुत्वा स्वतः, पत्रम्, शुक्लम्, रात्रिः इति वर्णं तथा अक्षरप्रमाणं परिवर्तयतु ।",
             "Open Aa to switch between System, Sepia, Light and Dark, and to change text size and line spacing.")),
        (L.T("ग्रन्थचयनम्", "Choose a text"),
         L.T("कस्यचित् ग्रन्थस्य उपरि स्पृष्ट्वा पठनं प्रारभताम् । प्रत्येकस्य ग्रन्थस्य स्वकीयः विभागः दृश्यते ।",
             "Click any text to start reading. Each text keeps its own sections.")),
        (L.T("पार्श्वे अध्ययनम्", "Read side by side"),
         L.T("पठन् ‘पार्श्वे’ इति विकल्पात् श्रीशाङ्करभाष्यं टीकां च पार्श्वयोः युगपत् पठितुं शक्यते ।",
             "While reading, turn on Side by side to read Shankara’s bhashya and the teeka together.")),
        (L.T("चिह्नितानि अनुवर्तनं च", "Bookmarks and resume"),
         L.T("पठिताः श्लोकाः चिह्नयितुं शक्यन्ते, ‘अनुवर्तताम्’ द्वारा पूर्वपठितस्थलं प्रति गन्तुं शक्यते ।",
             "Bookmark verses as you read, and use Continue to return to where you left off.")),
    ];

    private static string CollectionLabel(string id) => id switch
    {
        "prasthana" => L.T("प्रस्थानत्रयी", "Prasthanatrayi"),
        "prakarana" => L.T("प्रकरणग्रन्थाः", "Prakarana Granthas"),
        "stotra" => L.T("स्तोत्राणि", "Stotras"),
        "shishya" => L.T("शिष्यग्रन्थाः", "Disciple Works"),
        _ => id
    };

    private readonly AppState _state;
    private readonly App _app;
    private readonly DispatcherTimer _toastTimer;
    private readonly DispatcherTimer _savePrefsTimer;
    private bool _hasPendingPrefsSave;
    private bool _showAaPanel;
    private UniformGrid? _bookGrid;

    // The one search window of this reader, kept alive while the search is
    // open (or minimized to its chip), and the chip that carries it back.
    private SearchWindow? _searchWindow;
    private MinimizedSearchChip? _searchChip;
    private Point? _chipPosition;

    // Reader state & live controls (updated in-place without rebuilding the visual tree)
    private ReaderStyleState? _readerStyle;
    private ReaderCardContext? _readerCardContext;
    private ListBox? _entriesListBox;
    private List<object> _readerItems = [];
    private List<TocItem> _tocItems = [];
    private Border? _tocPane;
    private Border? _tocRule;
    private Border? _teekaBar;
    private Button? _tocToggleBtn;
    private Button? _moolaToggleBtn;
    private Button? _bhashyaToggleBtn;
    private Button? _teekaToggleBtn;
    private Button? _sideToggleBtn;
    private readonly List<(string Id, string NameSa, Button Btn)> _teekaOptionBtns = [];
    private readonly List<(string Pada, Button Btn)> _padaOptionBtns = [];
    private List<(int Number, Button Btn)> _chapterPillBtns = [];

    // The contents pane's grid and the verse being read (macOS parity).
    private WrapPanel? _tocGridPanel;
    private StackPanel? _adhikaranaPanel;
    private Border? _adhikaranaBlock;
    private TextBlock? _sectionLetter;
    private TextBlock? _verseLetter;
    private TextBlock? _verseSection;
    private TextBlock? _captionAdhikarana;
    private TextBlock? _captionHeading;
    private TextBlock? _captionMoola;
    private readonly List<(int EntryIndex, string Heading, Button Btn)> _tocNumberBtns = [];
    private StackPanel? _padaStack;
    private ScrollViewer? _padaScroll;
    private readonly List<Action<WpfPalette>> _readerPaletteUpdaters = [];

    // Scroll-follow state: highlight the top-most visible entry as the user
    // scrolls, without ever forcing a scroll. Programmatic jumps suppress the
    // follow until layout settles.
    private bool _suppressScrollFollow;
    private bool _inScrollFollow;
    private int _lastFollowedFlatIndex = -1;

    // Aa Popover live controls (updated in-place so slider drags never lose capture)
    private Border? _aaCard;
    private TextBlock? _aaTitleText;
    private Button? _aaCloseBtn;
    private readonly List<(string Code, Button Btn)> _aaLangBtns = [];
    private readonly List<(string Mode, Button Btn)> _aaThemeBtns = [];
    private bool _aaHasWarmthRow;
    private TextBlock? _warmthLabel;
    private Slider? _warmthSlider;
    private Button? _warmthReset;
    private TextBlock? _fontLabel;
    private Slider? _fontSlider;
    private Button? _fontReset;
    private TextBlock? _lineLabel;
    private Slider? _lineSlider;
    private Button? _lineReset;
    private bool _syncingAaUi;

    public MainWindow(AppState state, App app)
    {
        InitializeComponent();
        _state = state;
        _app = app;
        RootGrid.LayoutTransform = new ScaleTransform(_state.Prefs.UiScale, _state.Prefs.UiScale);

        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.0) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            ToastBorder.Visibility = Visibility.Collapsed;
        };

        _savePrefsTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _savePrefsTimer.Tick += (_, _) =>
        {
            _savePrefsTimer.Stop();
            if (_hasPendingPrefsSave)
            {
                _hasPendingPrefsSave = false;
                _state.SavePrefs();
            }
        };

        _state.ScrollToEntryRequested += OnScrollToEntryRequested;
        _state.PropertyChanged += OnSearchStateChanged;
        L.Changed += OnLanguageChanged;
        Title = L.T("अद्वैतग्रन्थाः", "Advaita GranthaaH");
        PreviewKeyDown += MainWindow_PreviewKeyDown;
        Closed += MainWindow_Closed;
        ScrollPeek.AttachHorizontalTouchpadScroll(this);

        RenderAll();
    }

    /// <summary>Called once at startup: the shared updater checks quietly
    /// when its interval is due (off by default).</summary>
    public void AutoCheckForUpdates() => SharedUpdates.For(_state).AutoCheckIfDue();

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _state.ScrollToEntryRequested -= OnScrollToEntryRequested;
        L.Changed -= OnLanguageChanged;
        _state.PropertyChanged -= OnSearchStateChanged;
        _searchWindow?.Close();
        _toastTimer.Stop();
        _savePrefsTimer.Stop();
        if (_hasPendingPrefsSave)
        {
            _hasPendingPrefsSave = false;
            _state.SavePrefs();
        }
    }

    private void OnLanguageChanged()
    {
        // Another window may have switched; adopt the process-wide language and
        // force the Aa card to be rebuilt (its labels are language-specific).
        _state.Prefs.UiLanguage = L.PrefValue(L.Current);
        _aaCard = null;
        _aaLangBtns.Clear();
        _aaThemeBtns.Clear();
        Title = L.T("अद्वैतग्रन्थाः", "Advaita GranthaaH");
        RenderAll();
    }

    private void ScheduleSavePrefs()
    {
        _hasPendingPrefsSave = true;
        _savePrefsTimer.Stop();
        _savePrefsTimer.Start();
    }

    private WpfPalette CurrentPalette => WpfPalette.Resolve(_state.Prefs.ThemeMode, _state.Prefs.SepiaWarmth);

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_state.TourStep is not null)
        {
            if (e.Key == Key.Left)
            {
                _state.PrevTourStep();
                UpdateAfterTourStepChanged();
                e.Handled = true;
                return;
            }
            if (e.Key == Key.Right)
            {
                _state.NextTourStep();
                UpdateAfterTourStepChanged();
                e.Handled = true;
                return;
            }
            if (e.Key == Key.Escape)
            {
                _state.SkipTour();
                UpdateAfterTourStepChanged();
                e.Handled = true;
                return;
            }
        }

        if (_showAaPanel && e.Key == Key.Escape)
        {
            _showAaPanel = false;
            RenderAaPopover(CurrentPalette);
            e.Handled = true;
            return;
        }

        if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.F:
                    OpenSearchDialog();
                    e.Handled = true;
                    break;
                case Key.N:
                    _app.OpenNewMainWindow();
                    e.Handled = true;
                    break;
                case Key.D1:
                case Key.NumPad1:
                    ApplyThemeModeChange("sepia");
                    e.Handled = true;
                    break;
                case Key.D2:
                case Key.NumPad2:
                    ApplyThemeModeChange("light");
                    e.Handled = true;
                    break;
                case Key.D3:
                case Key.NumPad3:
                    ApplyThemeModeChange("dark");
                    e.Handled = true;
                    break;
                case Key.OemPlus:
                case Key.Add:
                    _state.Prefs.FontSize = Math.Min(30, _state.Prefs.FontSize + 1);
                    ScheduleSavePrefs();
                    ApplyTypographyChange();
                    e.Handled = true;
                    break;
                case Key.OemMinus:
                case Key.Subtract:
                    _state.Prefs.FontSize = Math.Max(14, _state.Prefs.FontSize - 1);
                    ScheduleSavePrefs();
                    ApplyTypographyChange();
                    e.Handled = true;
                    break;
            }
        }
    }

    /// <summary>
    /// Opens the search, or brings the one open back — from the bar, from
    /// Ctrl+F, or from its own minimized chip. The window is modeless and
    /// kept alive, so picking a result reads in the page and comes back to
    /// the same answer.
    /// </summary>
    /// <summary>
    /// The search state changed: its sheet is shown or hidden, its chip
    /// appears in the reader's bar when minimized, and both go away when the
    /// search is closed. The chip is rebuilt so its words always say the
    /// answer as it stands.
    /// </summary>
    private void OnSearchStateChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(AppState.SearchOpen) or nameof(AppState.SearchMinimized)
            or nameof(AppState.SearchHits) or nameof(AppState.SearchQuery))
        {
            RefreshSearchChip();
        }
    }

    private void RefreshSearchChip()
    {
        SearchChipHost.Children.Clear();
        _searchChip = null;

        if (!_state.SearchOpen || !_state.SearchMinimized) return;

        var start = _chipPosition ?? new Point(16, 64);
        // Keep the chip inside the window it floats over.
        double maxLeft = Math.Max(0, SearchChipHost.ActualWidth - 160);
        double maxTop = Math.Max(0, SearchChipHost.ActualHeight - 40);
        start = new Point(
            double.IsFinite(start.X) ? Math.Clamp(start.X, 0, maxLeft) : 16,
            double.IsFinite(start.Y) ? Math.Clamp(start.Y, 0, maxTop) : 64);

        _searchChip = new MinimizedSearchChip(_state, CurrentPalette, OpenSearchDialog, start);
        Canvas.SetLeft(_searchChip, start.X);
        Canvas.SetTop(_searchChip, start.Y);
        SearchChipHost.Children.Add(_searchChip);

        _searchChip.MouseLeftButtonUp += (_, _) =>
        {
            if (_searchChip is not null) _chipPosition = _searchChip.Position;
        };
    }

    private void OpenSearchDialog()
    {
        _showAaPanel = false;
        AaPopoverHost.Visibility = Visibility.Collapsed;
        AaOverlay.Visibility = Visibility.Collapsed;
        _state.OpenSearch();

        if (_searchWindow is null)
        {
            _searchWindow = new SearchWindow(_state, CurrentPalette, OnSearchHitPicked) { Owner = this };
            _searchWindow.Closed += (_, _) => _searchWindow = null;
        }
        else
        {
            // The palette and language may have moved since it was made.
            _searchWindow = new SearchWindow(_state, CurrentPalette, OnSearchHitPicked) { Owner = this };
            _searchWindow.Closed += (_, _) => _searchWindow = null;
        }
        _searchWindow.Show();
        _searchWindow.Activate();
    }

    /// <summary>A result was picked: open the grantha on the very chunk that
    /// holds the occurrence, and centre that chunk in the page.</summary>
    private void OnSearchHitPicked(SearchHit hit)
    {
        // The query as it stands when the result is chosen: the reader's own
        // field was typed into while the window was open.
        var query = _state.SearchQuery.Trim();
        SelectableDevaChunk.SetHighlightQuery(RootGrid, query);
        _state.OpenHit(hit, out int flatIndex);
        RenderAll();
        // The verse is opened at its top, and the words stand a pageful down
        // inside a long ṭīkā: the page is moved on to the chunk that holds
        // them, so they are read, not hunted for.
        if (flatIndex >= 0 && !string.IsNullOrEmpty(query))
        {
            var (slice, chunk) = _state.HitChunk(hit) ?? (0, 0);
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => ScrollToMatchedWords(flatIndex, query, slice, chunk, hit));
        }
    }

    /// <summary>The flat row of a chapter's verse, or -1 when it is not built.</summary>
    private int FlatIndexOfEntry(int chapterNumber, int entryIndex)
    {
        var header = _readerItems
            .OfType<ReaderEntryHeaderRow>()
            .FirstOrDefault(x => x.ChapterNumber == chapterNumber && x.EntryIndex == entryIndex);
        return header?.FlatIndex ?? -1;
    }

    /// <summary>
    /// Brings the chunk that holds the searched words to the middle of the
    /// page. The verse is drawn as slices, each its own row, and the words
    /// stand in one chunk of one slice: that row is scrolled to, and the
    /// chunk inside it is centred by its own share of its slice, so the line
    /// the match sits on is on the screen without a scroll.
    /// </summary>
    private void ScrollToMatchedWords(int flatIndex, string query, int sliceIndex, int chunkIndex, SearchHit hit)
    {
        if (_entriesListBox is null || _readerItems.Count == 0) return;
        var row = FindRowContaining(flatIndex, sliceIndex, hit);
        if (row is null) return;

        _suppressScrollFollow = true;
        try
        {
            var scrollViewer = FindVisualChild<ScrollViewer>(_entriesListBox);
            _entriesListBox.ScrollIntoView(row);
            _entriesListBox.UpdateLayout();
            if (scrollViewer is null) return;
            if (_entriesListBox.ItemContainerGenerator.ContainerFromItem(row) is not FrameworkElement container) return;

            var chunk = FindChunkAt(container, sliceIndex, chunkIndex, query);
            var element = chunk is null ? container : (FrameworkElement)chunk;
            var pos = element.TransformToAncestor(scrollViewer).Transform(new Point(0, 0));
            double desiredY = Math.Max(0, (scrollViewer.ViewportHeight - element.ActualHeight) / 2);
            if (Math.Abs(pos.Y - desiredY) > 2)
            {
                scrollViewer.ScrollToVerticalOffset(Math.Max(0, scrollViewer.VerticalOffset + pos.Y - desiredY));
            }
        }
        finally
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => _suppressScrollFollow = false);
        }
    }

    /// <summary>
    /// The row of a verse at the slice the hit names. Stacked, the slices are
    /// one row each, bhāṣya slices then ṭīkā slices; side by side the two
    /// share a row, so the row is the slice's own index within its box.
    /// </summary>
    private object? FindRowContaining(int flatIndex, int sliceIndex, SearchHit hit)
    {
        int stackedIndex = 0;
        int sideIndex = 0;
        int bhashyaSlices = CountBhashyaSlices(flatIndex);
        foreach (var item in _readerItems)
        {
            switch (item)
            {
                case ReaderProseSliceRow row when row.FlatIndex == flatIndex:
                    bool wanted = hit.LayerEn == "Teeka"
                        ? stackedIndex == bhashyaSlices + sliceIndex
                        : stackedIndex == sliceIndex;
                    if (wanted) return row;
                    stackedIndex++;
                    break;
                case ReaderSplitSliceRow row when row.FlatIndex == flatIndex:
                    if (sideIndex == sliceIndex) return row;
                    sideIndex++;
                    break;
            }
        }
        return null;
    }

    private int CountBhashyaSlices(int flatIndex)
    {
        if (flatIndex < 0 || flatIndex >= _state.FlatEntries.Count) return 0;
        var entry = _state.FlatEntries[flatIndex].Entry;
        if (!_state.ShowBhashya || string.IsNullOrEmpty(entry.Bhashya)) return 0;
        return ProseSlicer.Slice(entry.Bhashya, 1600).Count;
    }

    /// <summary>The drawn chunk at the slice's <paramref name="chunkIndex"/>,
    /// counted in reading order inside the row — the chunk the search named.
    /// Falls back to the first chunk that holds the query.</summary>
    private static SelectableDevaChunk? FindChunkAt(DependencyObject root, int sliceIndex, int chunkIndex, string query)
    {
        var chunks = new List<SelectableDevaChunk>();
        CollectChunks(root, chunks);
        if (chunkIndex >= 0 && chunkIndex < chunks.Count) return chunks[chunkIndex];
        var needle = query.Replace('\u00A0', ' ');
        return chunks.FirstOrDefault(c => c.Text.Replace('\u00A0', ' ').Contains(needle, StringComparison.OrdinalIgnoreCase));
    }

    private static void CollectChunks(DependencyObject root, List<SelectableDevaChunk> into)
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is SelectableDevaChunk chunk) into.Add(chunk);
            CollectChunks(child, into);
        }
    }

    private void AaOverlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // The transparent overlay covers everything except the card, so this is
        // an outside click: consume it and close instead of reaching the UI below.
        e.Handled = true;
        if (!_showAaPanel) return;
        _showAaPanel = false;
        RenderAaPopover(CurrentPalette);
    }

    private static void OpenExternalUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // Opening the browser is best-effort; never crash the reader for it.
        }
    }

    private void ShowToast(string message)
    {
        ToastText.Text = message;
        ToastBorder.Background = CurrentPalette.Accent;
        ToastBorder.Visibility = Visibility.Visible;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void OnScrollToEntryRequested(int flatIndex)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => ScrollReaderToEntry(flatIndex));
    }

    private void ScrollReaderToEntry(int flatIndex)
    {
        if (_entriesListBox is null || _readerItems.Count == 0) return;

        // A programmatic jump must not be mistaken for user scrolling; ignore
        // ScrollChanged until layout has settled (next Loaded pass).
        _suppressScrollFollow = true;
        _lastFollowedFlatIndex = flatIndex;
        try
        {
            var target = _readerItems.OfType<ReaderEntryHeaderRow>().FirstOrDefault(x => x.FlatIndex == flatIndex);
            if (target is not null)
            {
                var scrollViewer = FindVisualChild<ScrollViewer>(_entriesListBox);
                _entriesListBox.ScrollIntoView(target);
                _entriesListBox.UpdateLayout();
                if (scrollViewer is not null &&
                    _entriesListBox.ItemContainerGenerator.ContainerFromItem(target) is FrameworkElement container)
                {
                    var pos = container.TransformToAncestor(scrollViewer).Transform(new Point(0, 0));
                    double desiredY = target.FlatIndex == 0 ? 0 : 12;
                    if (Math.Abs(pos.Y - desiredY) > 2)
                    {
                        scrollViewer.ScrollToVerticalOffset(Math.Max(0, scrollViewer.VerticalOffset + pos.Y - desiredY));
                    }
                }
            }

            UpdateTocSelection();
        }
        finally
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => _suppressScrollFollow = false);
        }
    }

    private void OnReaderScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (_suppressScrollFollow || _inScrollFollow) return;
        if (_state.ActiveBook is null || _entriesListBox is null) return;

        // Only follow the reader's own (outer) scroller; ignore the internal
        // scrollers of any selectable TextBox nested in a card.
        var scrollViewer = FindVisualChild<ScrollViewer>(_entriesListBox);
        if (scrollViewer is null || !ReferenceEquals(e.OriginalSource, scrollViewer)) return;

        int idx = GetTopVisibleEntryIndex();
        if (idx == _lastFollowedFlatIndex) return;
        _lastFollowedFlatIndex = idx;

        _inScrollFollow = true;
        try
        {
            int chapBefore = _state.ActiveChapterNum;
            string padaBefore = _state.ActivePada;
            _state.NoteVisibleFlatIndex(idx);
            _readerStyle?.SetActiveEntryIndex(idx);
            RefreshSidebarAfterScroll(chapBefore, padaBefore);
        }
        finally
        {
            _inScrollFollow = false;
        }
    }

    /// <summary>
    /// Keeps the sidebar in step with scroll-follow: crossing into another
    /// chapter rebuilds the chapter TOC + pada pills, while a pada change just
    /// re-filters the TOC and refreshes the pada highlights (macOS parity).
    /// </summary>
    private void RefreshSidebarAfterScroll(int chapterBefore, string padaBefore)
    {
        if (_state.ActiveChapterNum != chapterBefore)
        {
            RefreshChapterSidebar();
            return;
        }
        RefreshPadaPills();
        if (_state.ActivePada != padaBefore) RefreshTocFilter();
    }

    /// <summary>Rebuilds the chapter-scoped sidebar pieces after a chapter change.</summary>
    private void RefreshChapterSidebar()
    {
        var pal = CurrentPalette;

        foreach (var (num, btn) in _chapterPillBtns)
        {
            UiHelpers.UpdatePillButton(btn, null, pal, active: num == _state.ActiveChapterNum);
        }

        if (_padaStack is not null)
        {
            _padaStack.Children.Clear();
            _padaOptionBtns.Clear();
            foreach (var pada in _state.Padas)
            {
                BuildPadaPill(pada, pal);
            }
        }
        if (_padaScroll is not null)
        {
            _padaScroll.Visibility = _state.Padas.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        }

        RebuildTocItems();
    }

    private void RebuildTocItems()
    {
        if (_tocGridPanel is null) return;
        var pal = CurrentPalette;
        _tocItems = _state.GetVisibleToc().ToList();
        _tocNumberBtns.Clear();
        _tocGridPanel.Children.Clear();

        // The section's own opening is the section's box above, not a box of its
        // own: the grid holds the verses, each named by its own number.
        var gridItems = _tocItems
            .Where(t => string.IsNullOrEmpty(t.SubSection) || t.Heading != t.SubSection)
            .ToList();
        foreach (var item in gridItems)
        {
            var btn = UiHelpers.CreatePillButton(
                PaneLabels.VerseNumber(item.Heading) ?? "·",
                pal,
                active: item.EntryIndex == _state.ActiveEntryIndex,
                fontSize: 11,
                weight: FontWeights.SemiBold,
                padding: new Thickness(0, 0, 0, 0),
                cornerRadius: new CornerRadius(6));
            btn.Width = 26;
            btn.Height = 26;
            btn.Margin = new Thickness(0, 0, 4, 4);
            btn.ToolTip = item.Heading;
            int entryIndex = item.EntryIndex;
            btn.Click += (_, _) =>
            {
                int flat = _state.FlatIndexFor(_state.ActiveChapterNum, entryIndex);
                if (flat < 0) return;
                _state.SelectFlatEntry(flat);
                RenderAll();
            };
            _tocNumberBtns.Add((item.EntryIndex, item.Heading, btn));
            _tocGridPanel.Children.Add(btn);
        }

        // The pane's letters: the section's own unit, the verses' unit, and the
        // section being read.
        var book = _state.ActiveBook;
        if (book is not null)
        {
            var chapterUnit = SanskritFormat.DivisionTerms(book.Id, book.Collection).Singular;
            var chapterLetter = PaneLabels.Letter(chapterUnit);
            var sectionLetter = _state.Padas.Count > 1
                ? PaneLabels.SectionLetter(_state.Padas, book.Id)
                : null;
            if (_sectionLetter is not null)
            {
                _sectionLetter.Text = sectionLetter ?? "";
                _sectionLetter.Visibility = sectionLetter is null ? Visibility.Collapsed : Visibility.Visible;
            }
            if (_verseLetter is not null)
            {
                _verseLetter.Text = PaneLabels.VerseLetter(_tocItems.Select(t => t.Heading).ToList(), sectionLetter, chapterLetter);
            }
            if (_verseSection is not null)
            {
                _verseSection.Text = _tocItems.FirstOrDefault()?.SubSection ?? "";
            }
        }

        // The section's adhikaraṇas, in the order they are read.
        if (_adhikaranaPanel is not null && _adhikaranaBlock is not null)
        {
            _adhikaranaPanel.Children.Clear();
            var names = _tocItems
                .Where(t => !string.IsNullOrEmpty(t.Adhikarana))
                .Select(t => t.Adhikarana)
                .Distinct()
                .ToList();
            _adhikaranaBlock.Visibility = names.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            var activeAdhikarana = _tocItems.FirstOrDefault(t => t.EntryIndex == _state.ActiveEntryIndex)?.Adhikarana;
            foreach (var name in names)
            {
                bool selected = name == activeAdhikarana;
                var entry = _tocItems.First(t => t.Adhikarana == name);
                var text = new TextBlock
                {
                    Text = name,
                    FontFamily = UiHelpers.DevaFont,
                    FontSize = 11.5,
                    FontWeight = selected ? FontWeights.Bold : FontWeights.SemiBold,
                    Foreground = selected ? pal.Accent : pal.Text,
                    TextWrapping = TextWrapping.Wrap,
                    Padding = new Thickness(7, 4, 7, 4)
                };
                var itemButton = new Button
                {
                    Content = text,
                    Background = System.Windows.Media.Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Padding = new Thickness(0),
                    Cursor = System.Windows.Input.Cursors.Hand,
                    ToolTip = name
                };
                int entryIndex = entry.EntryIndex;
                itemButton.Click += (_, _) =>
                {
                    int flat = _state.FlatIndexFor(_state.ActiveChapterNum, entryIndex);
                    if (flat < 0) return;
                    _state.SelectFlatEntry(flat);
                    RenderAll();
                };
                _adhikaranaPanel.Children.Add(itemButton);
            }
        }

        UpdateTocSelection();
    }

    /// <summary>Moves the grid's filled box and the caption to the verse being
    /// read, without rebuilding the boxes.</summary>
    private void UpdateTocSelection()
    {
        var pal = CurrentPalette;
        foreach (var (entryIndex, heading, btn) in _tocNumberBtns)
        {
            UiHelpers.UpdatePillButton(btn, PaneLabels.VerseNumber(heading) ?? "·", pal,
                active: entryIndex == _state.ActiveEntryIndex);
        }
        var active = _tocItems.FirstOrDefault(t => t.EntryIndex == _state.ActiveEntryIndex);
        if (_captionAdhikarana is not null) _captionAdhikarana.Text = active?.Adhikarana ?? "";
        if (_captionHeading is not null) _captionHeading.Text = active?.Heading ?? "";
        if (_captionMoola is not null) _captionMoola.Text = active?.MoolaPreview ?? "";
    }

    /// <summary>Re-filter the TOC grid to the active pada while scrolling
    /// (macOS parity).</summary>
    private void RefreshTocFilter() => RebuildTocItems();

    private void RefreshPadaPills()
    {
        if (_padaOptionBtns.Count == 0) return;
        var pal = CurrentPalette;
        foreach (var (pada, btn) in _padaOptionBtns)
        {
            bool active = pada == _state.ActivePada;
            UiHelpers.UpdatePillButton(btn, null, pal, active: active, solid: active);
        }
    }

    private void BuildPadaPill(string pada, WpfPalette pal)
    {
        if (_padaStack is null) return;
        bool active = pada == _state.ActivePada;
        var pBtn = UiHelpers.CreatePillButton(
            PaneLabels.SectionNumber(pada) ?? "·",
            pal,
            active: active,
            solid: active,
            fontSize: 11.5,
            weight: FontWeights.SemiBold,
            padding: new Thickness(0, 0, 0, 0),
            cornerRadius: new CornerRadius(6));
        pBtn.Width = 28;
        pBtn.Height = 26;
        pBtn.Margin = new Thickness(0, 0, 4, 0);
        pBtn.ToolTip = pada;
        pBtn.Click += (_, _) =>
        {
            _state.SelectPada(pada);
            RenderAll();
        };
        _padaOptionBtns.Add((pada, pBtn));
        _padaStack.Children.Add(pBtn);
    }

    private int GetTopVisibleEntryIndex()
    {
        if (_entriesListBox is null) return _state.ActiveFlatIndex;
        var scrollViewer = FindVisualChild<ScrollViewer>(_entriesListBox);
        if (scrollViewer is null) return _state.ActiveFlatIndex;

        foreach (var item in _readerItems)
        {
            if (item is not IReaderEntryRow row) continue;
            if (_entriesListBox.ItemContainerGenerator.ContainerFromItem(item) is FrameworkElement fe)
            {
                var top = fe.TransformToAncestor(scrollViewer).Transform(new Point(0, 0)).Y;
                if (top + fe.ActualHeight > 24)
                {
                    return row.FlatIndex;
                }
            }
        }
        return _state.ActiveFlatIndex;
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T typed) return typed;
            var found = FindVisualChild<T>(child);
            if (found is not null) return found;
        }
        return null;
    }

    private void RenderAll()
    {
        var pal = CurrentPalette;
        WpfPalette.ApplyScrollBrushes(pal);
        RootGrid.Background = pal.Bg;
        ContentHost.IsHitTestVisible = _state.TourStep is null;

        ResetReaderRefs();
        ContentHost.Children.Clear();
        if (_state.ActiveBook is not null)
        {
            ContentHost.Children.Add(BuildReaderView(pal, _state.ActiveBook));
        }
        else
        {
            ContentHost.Children.Add(BuildLibraryView(pal));
        }

        RenderAaPopover(pal);
        RenderTour();
    }

    private void ResetReaderRefs()
    {
        _readerStyle = null;
        _readerCardContext = null;
        _entriesListBox = null;
        _readerItems = [];
        _tocItems = [];
        _tocGridPanel = null;
        _adhikaranaPanel = null;
        _adhikaranaBlock = null;
        _sectionLetter = null;
        _verseLetter = null;
        _verseSection = null;
        _captionAdhikarana = null;
        _captionHeading = null;
        _captionMoola = null;
        _tocNumberBtns.Clear();
        _tocPane = null;
        _teekaBar = null;
        _tocToggleBtn = null;
        _moolaToggleBtn = null;
        _bhashyaToggleBtn = null;
        _teekaToggleBtn = null;
        _sideToggleBtn = null;
        _teekaOptionBtns.Clear();
        _padaOptionBtns.Clear();
        _chapterPillBtns = [];
        _padaStack = null;
        _padaScroll = null;
        _readerPaletteUpdaters.Clear();
        _suppressScrollFollow = false;
        _inScrollFollow = false;
        _lastFollowedFlatIndex = -1;
    }

    private void UpdateAfterTourStepChanged()
    {
        ContentHost.IsHitTestVisible = _state.TourStep is null;
        if (_state.ActiveBook is null)
        {
            RenderAll();
        }
        else
        {
            RenderTour();
        }
    }

    /// <summary>The page's face: the bundled Eczar serif, or the device's
    /// own Devanagari. Only the scripture changes.</summary>
    private void ApplyGranthaFont(bool grantha)
    {
        if (_state.Prefs.GranthaFont == grantha) return;
        _state.Prefs.GranthaFont = grantha;
        ScheduleSavePrefs();
        UiHelpers.DevaFamily = grantha
            ? new FontFamily(new Uri("pack://application:,,,/"), "./Fonts/#Eczar")
            : new FontFamily("Nirmala UI, Sanskrit Text, Mangal, Segoe UI");
        // The window's own font comes from the resource, so it follows here.
        if (Application.Current is { } app)
        {
            app.Resources["DevaFont"] = UiHelpers.DevaFamily;
        }
        FontFamily = UiHelpers.DevaFamily;
        if (_state.ActiveBook is not null)
        {
            var pal = CurrentPalette;
            ApplyReaderPalette(pal);
            RenderAaPopover(pal);
        }
        else
        {
            RenderAll();
        }
    }

    private void ApplyThemeModeChange(string mode)
    {
        _state.Prefs.ThemeMode = mode;
        ScheduleSavePrefs();
        if (_state.ActiveBook is not null && _readerStyle is not null)
        {
            var pal = CurrentPalette;
            ApplyReaderPalette(pal);
            RenderAaPopover(pal);
        }
        else
        {
            RenderAll();
        }
    }

    private void ApplyTypographyChange()
    {
        if (_state.ActiveBook is not null && _readerStyle is not null)
        {
            _readerStyle.UpdateTypography(_state.Prefs.FontSize, _state.Prefs.LineSpacing);
            if (_showAaPanel)
            {
                SyncAaPopoverValues(CurrentPalette);
            }
        }
        else
        {
            var pal = CurrentPalette;
            if (_showAaPanel)
            {
                SyncAaPopoverValues(pal);
            }
        }
    }

    private void ApplyReaderPalette(WpfPalette pal)
    {
        WpfPalette.ApplyScrollBrushes(pal);
        RootGrid.Background = pal.Bg;
        _readerStyle?.UpdatePalette(pal);
        foreach (var updater in _readerPaletteUpdaters)
        {
            updater(pal);
        }
    }

    private UIElement BuildLibraryView(WpfPalette pal)
    {
        var root = new DockPanel();

        // Topbar: brand only.
        var topbarContent = new DockPanel { LastChildFill = false };

        var brand = new TextBlock
        {
            Text = L.T("अद्वैतग्रन्थाः", "Advaita GranthaaH"),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Accent,
            VerticalAlignment = VerticalAlignment.Center
        };
        DockPanel.SetDock(brand, Dock.Left);
        topbarContent.Children.Add(brand);

        var rightBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (_state.ReadingState is { } rs)
        {
            var contBtn = UiHelpers.CreatePillButton("▶ " + L.T("अनुवर्तताम्", "Continue"), pal, active: _state.TourStep == 5);
            contBtn.Margin = new Thickness(0, 0, 8, 0);
            contBtn.Click += (_, _) =>
            {
                _state.OpenBook(rs.BookId, rs.ChapterNumber, rs.EntryIndex);
                RenderAll();
            };
            rightBtns.Children.Add(contBtn);
        }

        var searchBtn = UiHelpers.CreatePillButton("🔍", pal, active: _state.TourStep == 1);
        searchBtn.Margin = new Thickness(0, 0, 8, 0);
        searchBtn.ToolTip = L.T("अन्वेषणम् (Ctrl+F)", "Search (Ctrl+F)");
        searchBtn.Click += (_, _) => OpenSearchDialog();
        rightBtns.Children.Add(searchBtn);

        var winBtn = UiHelpers.CreatePillButton("⧉", pal, active: false);
        winBtn.Margin = new Thickness(0, 0, 8, 0);
        winBtn.ToolTip = L.T("नूतनगवाक्षः (Ctrl+N)", "New window (Ctrl+N)");
        winBtn.Click += (_, _) => _app.OpenNewMainWindow();
        rightBtns.Children.Add(winBtn);

        var aaBtn = UiHelpers.CreatePillButton(L.T("अआ", "Aa"), pal, active: _state.TourStep == 2, weight: FontWeights.Bold);
        aaBtn.ToolTip = L.T("प्रदर्शनम्", "Display");
        aaBtn.Click += (_, _) =>
        {
            _showAaPanel = !_showAaPanel;
            RenderAaPopover(CurrentPalette);
        };
        rightBtns.Children.Add(aaBtn);

        DockPanel.SetDock(rightBtns, Dock.Right);
        topbarContent.Children.Add(rightBtns);

        var topbar = new Border
        {
            Background = pal.Card,
            BorderBrush = pal.Border,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(16, 10, 16, 10),
            Child = topbarContent
        };
        DockPanel.SetDock(topbar, Dock.Top);
        root.Children.Add(topbar);

        // Left Sidebar (244px)
        var sidebarContent = new DockPanel();

        var colStack = new StackPanel { Orientation = Orientation.Vertical };
        foreach (var colId in CollectionIds)
        {
            int count = _state.Catalog.Count(b => b.Collection == colId);
            bool isActive = !_state.ShowBookmarks && _state.ActiveCollection == colId;

            var row = new DockPanel();
            var lbl = new TextBlock
            {
                Text = CollectionLabel(colId),
                FontFamily = UiHelpers.DevaFont,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = isActive ? pal.Accent : pal.Text
            };
            DockPanel.SetDock(lbl, Dock.Left);

            var cnt = new TextBlock
            {
                Text = L.Num(count),
                FontFamily = UiHelpers.DevaFont,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = isActive ? pal.Accent : pal.Text,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DockPanel.SetDock(cnt, Dock.Right);
            row.Children.Add(lbl);
            row.Children.Add(cnt);

            var card = new Border
            {
                Background = isActive ? pal.AccentSoft : pal.Bg,
                BorderBrush = isActive ? pal.Accent : pal.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 6),
                Child = row
            };

            var colBtn = UiHelpers.CreatePlainButton(card);
            var capturedId = colId;
            colBtn.Click += (_, _) =>
            {
                _state.ShowBookmarks = false;
                _state.ActiveCollection = capturedId;
                RenderAll();
            };
            colStack.Children.Add(colBtn);
        }

        var colWrapper = new Border
        {
            BorderBrush = _state.TourStep == 0 ? pal.Accent : Brushes.Transparent,
            BorderThickness = new Thickness(_state.TourStep == 0 ? 2 : 0),
            CornerRadius = new CornerRadius(11),
            Padding = new Thickness(_state.TourStep == 0 ? 4 : 0),
            Child = colStack
        };
        DockPanel.SetDock(colWrapper, Dock.Top);
        sidebarContent.Children.Add(colWrapper);

        var bottomStack = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Bottom };

        string version = typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "";
        string tagline = L.T("पूर्णतया अन्तर्जालरहितम्", "Fully offline");
        bottomStack.Children.Add(new TextBlock
        {
            Text = string.IsNullOrEmpty(version) ? tagline : $"{tagline} · {version}",
            FontFamily = UiHelpers.DevaFont,
            FontSize = 10.5,
            Foreground = pal.Muted,
            Opacity = 0.62,
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 0, 0, 7)
        });

        bottomStack.Children.Add(new Border
        {
            Height = 1,
            Background = pal.Border,
            Margin = new Thickness(0, 0, 0, 8)
        });

        bool bmActive = _state.ShowBookmarks || _state.TourStep == 5;
        var bmIcon = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        bmIcon.Children.Add(new TextBlock
        {
            Text = _state.ShowBookmarks ? "★" : "☆",
            FontFamily = UiHelpers.DevaFont,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = bmActive ? pal.Accent : pal.Text,
            VerticalAlignment = VerticalAlignment.Center
        });
        bmIcon.Children.Add(new TextBlock
        {
            Text = L.Num(_state.Bookmarks.Count),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Foreground = bmActive ? pal.Accent : pal.Text,
            Margin = new Thickness(4, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        });

        var footerRow = new DockPanel { LastChildFill = false };
        var leftIcons = new StackPanel { Orientation = Orientation.Horizontal };
        var bmBtn = UiHelpers.CreateFooterButton(
            bmIcon,
            L.T("चिह्नितानि", "Bookmarks"),
            bmActive,
            pal,
            () =>
            {
                _state.ShowBookmarks = !_state.ShowBookmarks;
                RenderAll();
            });
        bmBtn.Margin = new Thickness(0, 0, 6, 0);
        leftIcons.Children.Add(bmBtn);

        var tourBtn = UiHelpers.CreateFooterButton(
            UiHelpers.CreateNamasteIcon(pal.Text, 15),
            L.T("स्वागत-परिचयः", "Welcome tour"),
            false,
            pal,
            () =>
            {
                _state.TourStep = 0;
                RenderAll();
            });
        tourBtn.Margin = new Thickness(0, 0, 6, 0);
        leftIcons.Children.Add(tourBtn);

        // The in-app updater (macOS parity): checks GitHub, verifies the
        // setup's SHA-256, installs and relaunches. Off by default.
        var updatesBtn = UiHelpers.CreateFooterButton(
            new TextBlock
            {
                Text = "⟳",
                FontFamily = UiHelpers.DevaFont,
                FontSize = 13,
                Foreground = pal.Text,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            },
            L.T("अद्यतनानि", "Updates"),
            false,
            pal,
            () =>
            {
                var win = new UpdatesWindow(SharedUpdates.For(_state), CurrentPalette) { Owner = this };
                win.ShowDialog();
            });
        leftIcons.Children.Add(updatesBtn);

        var rightIcons = new StackPanel { Orientation = Orientation.Horizontal };
        var websiteBtn = UiHelpers.CreateFooterButton(
            UiHelpers.CreateGlobeIcon(pal.Text, 13),
            L.T("जालस्थानम्", "Website"),
            false,
            pal,
            () => OpenExternalUrl(WebsiteUrl));
        websiteBtn.Margin = new Thickness(0, 0, 6, 0);
        rightIcons.Children.Add(websiteBtn);

        rightIcons.Children.Add(UiHelpers.CreateFooterButton(
            UiHelpers.CreateGitHubMark(pal.Text, 14),
            "GitHub",
            false,
            pal,
            () => OpenExternalUrl(GitHubUrl)));

        DockPanel.SetDock(rightIcons, Dock.Right);
        footerRow.Children.Add(rightIcons);
        DockPanel.SetDock(leftIcons, Dock.Left);
        footerRow.Children.Add(leftIcons);
        bottomStack.Children.Add(footerRow);

        DockPanel.SetDock(bottomStack, Dock.Bottom);
        sidebarContent.Children.Add(bottomStack);

        var sidebar = new Border
        {
            Width = 244,
            Background = pal.Card,
            BorderBrush = pal.Border,
            BorderThickness = new Thickness(0, 0, 1, 0),
            Padding = new Thickness(12),
            Child = sidebarContent
        };
        DockPanel.SetDock(sidebar, Dock.Left);
        root.Children.Add(sidebar);

        // Right Main Area
        var mainDock = new DockPanel();

        var headerDock = new DockPanel { LastChildFill = false };
        var titleStack = new StackPanel { Orientation = Orientation.Vertical };
        string activeColLabel = CollectionLabel(_state.ActiveCollection);
        titleStack.Children.Add(new TextBlock
        {
            Text = _state.ShowBookmarks ? L.T("चिह्नितानि", "Bookmarks") : activeColLabel,
            FontFamily = UiHelpers.DevaFont,
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Text
        });
        titleStack.Children.Add(new TextBlock
        {
            Text = _state.ShowBookmarks
                ? L.T("चिह्निताः मन्त्राः श्लोकाश्च", "Bookmarked verses")
                : SectionCredit(_state.ActiveCollection),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 13,
            Foreground = pal.Muted,
            Margin = new Thickness(0, 2, 0, 0)
        });
        DockPanel.SetDock(titleStack, Dock.Left);
        headerDock.Children.Add(titleStack);

        if (!_state.ShowBookmarks)
        {
            var filterGrid = new Grid { Width = 260 };
            var filterBox = new TextBox
            {
                Text = _state.LibraryFilter,
                FontFamily = UiHelpers.DevaFont,
                FontSize = 14,
                Foreground = pal.Text,
                CaretBrush = pal.Accent,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                VerticalContentAlignment = VerticalAlignment.Center,
                IsEnabled = _state.TourStep is null
            };
            var filterPlaceholder = new TextBlock
            {
                Text = L.T("ग्रन्थान्वेषणम्", "Search the library"),
                FontFamily = UiHelpers.DevaFont,
                FontSize = 14,
                Foreground = pal.Muted,
                IsHitTestVisible = false,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = string.IsNullOrEmpty(_state.LibraryFilter) ? Visibility.Visible : Visibility.Collapsed
            };
            filterBox.TextChanged += (_, _) =>
            {
                _state.LibraryFilter = filterBox.Text;
                filterPlaceholder.Visibility = string.IsNullOrEmpty(filterBox.Text) ? Visibility.Visible : Visibility.Collapsed;
                RefreshBookGrid(pal);
            };
            filterGrid.Children.Add(filterBox);
            filterGrid.Children.Add(filterPlaceholder);

            var filterBorder = new Border
            {
                Background = pal.Bg,
                BorderBrush = pal.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 7, 12, 7),
                VerticalAlignment = VerticalAlignment.Center,
                Child = filterGrid
            };
            DockPanel.SetDock(filterBorder, Dock.Right);
            headerDock.Children.Add(filterBorder);
        }

        var subHeader = new Border
        {
            Background = pal.Card,
            BorderBrush = pal.Border,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(20, 12, 20, 12),
            Child = headerDock
        };
        DockPanel.SetDock(subHeader, Dock.Top);
        mainDock.Children.Add(subHeader);

        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        if (_state.ShowBookmarks)
        {
            _bookGrid = null;
            scroll.Content = BuildBookmarksList(pal);
        }
        else
        {
            _bookGrid = new UniformGrid { Columns = 3, Margin = new Thickness(20) };
            scroll.SizeChanged += (_, e) =>
            {
                if (_bookGrid is not null)
                {
                    int cols = Math.Max(1, (int)((e.NewSize.Width - 40) / 284.0));
                    if (_bookGrid.Columns != cols) _bookGrid.Columns = cols;
                }
            };
            RefreshBookGrid(pal);
            scroll.Content = _bookGrid;
        }
        mainDock.Children.Add(scroll);
        root.Children.Add(mainDock);

        return root;
    }

    private string SectionCredit(string collection)
    {
        var authors = _state.Catalog
            .Where(b => b.Collection == collection && !string.IsNullOrEmpty(b.AuthorSa))
            .Select(b => b.AuthorSa)
            .ToHashSet(StringComparer.Ordinal);

        if (authors.Count > 1) return L.T("विविधाः आचार्याः", "Various authors");
        if (authors.Count == 0) return "";

        string author = authors.First();
        if (!L.IsEnglish)
        {
            return collection == "prasthana" && author == ShankaraAuthor
                ? L.T("शाङ्करभाष्यसहितम्", "With Adi Shankara’s commentary")
                : author;
        }
        if (author == ShankaraAuthor)
        {
            return collection == "prasthana" ? "With Adi Shankara’s commentary" : "By Adi Shankara";
        }
        return author;
    }

    private bool CollectionHasMixedAuthors(string collection) =>
        _state.Catalog
            .Where(b => b.Collection == collection && !string.IsNullOrEmpty(b.AuthorSa))
            .Select(b => b.AuthorSa)
            .Distinct(StringComparer.Ordinal)
            .Count() > 1;

    private void RefreshBookGrid(WpfPalette pal)
    {
        if (_bookGrid is null) return;
        _bookGrid.Children.Clear();
        var books = _state.GetFilteredBooks();
        bool showAuthor = CollectionHasMixedAuthors(_state.ActiveCollection);
        for (int i = 0; i < books.Count; i++)
        {
            var book = books[i];
            bool highlighted = _state.TourStep == 3 && i == 0;
            _bookGrid.Children.Add(BuildBookCard(book, pal, highlighted, showAuthor));
        }
    }

    private UIElement BuildBookCard(BookSummary book, WpfPalette pal, bool highlighted, bool showAuthor)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical };

        stack.Children.Add(new TextBlock
        {
            Text = book.TitleSa,
            FontFamily = UiHelpers.DevaFont,
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Text,
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            ToolTip = book.TitleSa
        });

        if (L.IsEnglish && !string.IsNullOrEmpty(book.TitleEn))
        {
            stack.Children.Add(new TextBlock
            {
                Text = book.TitleEn,
                FontFamily = UiHelpers.DevaFont,
                FontSize = 12,
                Foreground = pal.Muted,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 2, 0, 0),
                ToolTip = book.TitleEn
            });
        }

        var chapterRow = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 6, 0, 0) };
        var chapterCountText = new TextBlock
        {
            Text = SanskritFormat.FormatDivisionCount(book.Id, book.Collection, book.ChapterCount, L.IsEnglish),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 13.5,
            Foreground = pal.Muted,
            VerticalAlignment = VerticalAlignment.Center
        };
        DockPanel.SetDock(chapterCountText, Dock.Left);
        chapterRow.Children.Add(chapterCountText);

        if (book.TeekaOptions.Count > 1)
        {
            var badge = new Border
            {
                Background = pal.AccentSoft,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(8, 0, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = L.T($"+{L.Num(book.TeekaOptions.Count)} व्याख्या", $"+{book.TeekaOptions.Count} commentaries"),
                    FontFamily = UiHelpers.DevaFont,
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = pal.Accent
                }
            };
            DockPanel.SetDock(badge, Dock.Right);
            chapterRow.Children.Add(badge);
        }
        stack.Children.Add(chapterRow);

        // How far the book has been read: a thin bar and its percentage.
        // A grantha with no reading behind it shows neither, as on macOS
        // (user instruction, 2026-12-14: drop "not opened yet").
        if (_state.BookProgress.TryGetValue(book.Id, out var progress))
        {
            var progRow = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 8, 0, 0) };
            var headingText = new TextBlock
            {
                Text = progress.Heading,
                FontFamily = UiHelpers.DevaFont,
                FontSize = 12.5,
                // In the accent, as the bar is: it is where you stopped.
                Foreground = pal.Accent,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 6, 0, 0)
            };
            if (!string.IsNullOrWhiteSpace(progress.Heading))
            {
                stack.Children.Add(headingText);
            }
            var percentText = new TextBlock
            {
                Text = $"{L.Num(progress.Percent)}%",
                FontFamily = UiHelpers.DevaFont,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = pal.Accent,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0)
            };
            DockPanel.SetDock(percentText, Dock.Right);
            progRow.Children.Add(percentText);
            var barGrid = new Grid { Height = 3, VerticalAlignment = VerticalAlignment.Center };
            barGrid.Children.Add(new Border
            {
                Background = pal.AccentSoft,
                CornerRadius = new CornerRadius(2)
            });
            barGrid.Children.Add(new Border
            {
                Background = pal.Accent,
                CornerRadius = new CornerRadius(2),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 210 * Math.Clamp(progress.Percent, 0, 100) / 100.0
            });
            progRow.Children.Add(barGrid);
            stack.Children.Add(progRow);
        }

        if (showAuthor && !string.IsNullOrEmpty(book.AuthorSa))
        {
            stack.Children.Add(new TextBlock
            {
                Text = SplitAuthor(book.AuthorSa),
                FontFamily = UiHelpers.DevaFont,
                FontSize = 12.5,
                Foreground = pal.Muted,
                TextWrapping = TextWrapping.Wrap,
                MaxHeight = 36,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 6, 0, 0)
            });
        }

        if (book.TeekaOptions.Count > 0)
        {
            stack.Children.Add(new TextBlock
            {
                Text = string.Join(" • ", book.TeekaOptions.Select(t => t.NameSa)),
                FontFamily = UiHelpers.DevaFont,
                FontSize = 12,
                Foreground = pal.Accent,
                TextWrapping = TextWrapping.Wrap,
                MaxHeight = 32,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 4, 0, 0)
            });
        }

        var card = new Border
        {
            Height = 180,
            Background = pal.Card,
            BorderBrush = highlighted ? pal.Accent : pal.Border,
            BorderThickness = new Thickness(highlighted ? 2 : 1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(16),
            Margin = new Thickness(7),
            ClipToBounds = true,
            Child = stack
        };
        // Border corner radius does not clip its child by default; clip explicitly
        // so wrapped author/teeka lines can never paint outside the rounded card.
        card.SizeChanged += (_, e) =>
        {
            if (e.NewSize.Width > 0 && e.NewSize.Height > 0)
            {
                card.Clip = new RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height), 14, 14);
            }
        };

        var btn = UiHelpers.CreatePlainButton(card);
        btn.Click += (_, _) =>
        {
            // A grantha with a place recorded opens there, not at its first
            // verse: the card carries the chapter and the verse it stopped at.
            var at = _state.BookProgress.TryGetValue(book.Id, out var progress) ? progress : null;
            _state.OpenBookAtEntry(book.Id, at?.EntryId, at?.Chapter);
            RenderAll();
        };
        return btn;
    }

    private static string SplitAuthor(string author)
    {
        int idx = author.IndexOf(" (", StringComparison.Ordinal);
        if (idx <= 0) return author;
        return author[..idx] + "\n" + author[(idx + 1)..].Trim();
    }

    private UIElement BuildBookmarksList(WpfPalette pal)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(20) };
        if (_state.Bookmarks.Count == 0)
        {
            stack.Children.Add(new TextBlock
            {
                Text = L.T("चिह्नितानि न सन्ति । पठन् ☆ नुदतु ।", "No bookmarks yet. Tap ☆ while reading."),
                FontFamily = UiHelpers.DevaFont,
                FontSize = 15,
                Foreground = pal.Muted,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 60, 0, 0)
            });
            return stack;
        }

        foreach (var bm in _state.Bookmarks)
        {
            var inner = new StackPanel { Orientation = Orientation.Vertical };
            var hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            var left = new TextBlock
            {
                Text = $"{bm.BookTitleSa} • {bm.Heading}",
                FontFamily = UiHelpers.DevaFont,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = pal.Accent
            };
            DockPanel.SetDock(left, Dock.Left);
            var right = new TextBlock
            {
                Text = SanskritFormat.FormatDivisionItem(bm.BookId, bm.Collection, bm.ChapterNumber, L.IsEnglish),
                FontFamily = UiHelpers.DevaFont,
                FontSize = 12,
                Foreground = pal.Muted
            };
            DockPanel.SetDock(right, Dock.Right);
            hdr.Children.Add(right);
            hdr.Children.Add(left);
            inner.Children.Add(hdr);

            inner.Children.Add(new TextBlock
            {
                Text = bm.MoolaPreview,
                FontFamily = UiHelpers.DevaFont,
                FontSize = 14,
                Foreground = pal.Text,
                TextWrapping = TextWrapping.Wrap,
                MaxHeight = 44,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            var card = new Border
            {
                Background = pal.Card,
                BorderBrush = pal.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14),
                Margin = new Thickness(0, 0, 0, 10),
                Child = inner
            };
            var btn = UiHelpers.CreatePlainButton(card);
            var captured = bm;
            btn.Click += (_, _) =>
            {
                _state.OpenBook(captured.BookId, captured.ChapterNumber, captured.EntryIndex);
                RenderAll();
            };
            stack.Children.Add(btn);
        }
        return stack;
    }

    private UIElement BuildReaderView(WpfPalette pal, BookSummary book)
    {
        var root = new DockPanel();
        var chapTitle = _state.Chapters.FirstOrDefault(c => c.Number == _state.ActiveChapterNum)?.TitleSa ?? "";

        _readerStyle = new ReaderStyleState(
            pal,
            _state.Prefs.FontSize,
            _state.Prefs.LineSpacing,
            _state.ShowMoola,
            _state.ShowBhashya,
            _state.ShowTeeka,
            _state.SideBySide,
            _state.ActiveTeekaId,
            _state.ActiveFlatIndex);

        _readerCardContext = new ReaderCardContext
        {
            State = _state,
            Style = _readerStyle,
            NavigateInReader = NavigateInReader,
            ShowToast = ShowToast,
            JumpPrevSection = () => { _state.JumpToPrevSection(); RenderAll(); },
            JumpNextSection = () => { _state.JumpToNextSection(); RenderAll(); }
        };
        var cardContext = _readerCardContext;

        // Reader Topbar
        var topDock = new DockPanel { LastChildFill = false };
        var leftGroup = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        var backBtn = UiHelpers.CreatePillButton("← " + L.T("ग्रन्थालयः", "Library"), pal, active: false);
        backBtn.Margin = new Thickness(0, 0, 8, 0);
        backBtn.ToolTip = L.T("ग्रन्थालयः", "Library");
        backBtn.Click += (_, _) =>
        {
            _state.CloseBookToLibrary();
            RenderAll();
        };
        _readerPaletteUpdaters.Add(p => UiHelpers.UpdatePillButton(backBtn, null, p, active: false));
        leftGroup.Children.Add(backBtn);

        string tocLabel = L.T("☰ सूची", "☰ Contents");
        _tocToggleBtn = UiHelpers.CreatePillButton(tocLabel, pal, active: _state.ShowToc);
        _tocToggleBtn.Margin = new Thickness(0, 0, 10, 0);
        _tocToggleBtn.ToolTip = L.T("विषयसूची", "Contents");
        _tocToggleBtn.Click += (_, _) =>
        {
            _state.ShowToc = !_state.ShowToc;
            if (_tocToggleBtn is not null)
            {
                UiHelpers.UpdatePillButton(_tocToggleBtn, null, CurrentPalette, active: _state.ShowToc);
            }
            if (_tocPane is not null)
            {
                _tocPane.Visibility = _state.ShowToc ? Visibility.Visible : Visibility.Collapsed;
            }
            if (_tocRule is not null)
            {
                _tocRule.Visibility = _state.ShowToc ? Visibility.Visible : Visibility.Collapsed;
            }
        };
        _readerPaletteUpdaters.Add(p =>
        {
            if (_tocToggleBtn is not null) UiHelpers.UpdatePillButton(_tocToggleBtn, null, p, active: _state.ShowToc);
        });
        leftGroup.Children.Add(_tocToggleBtn);

        var titleStack = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
        var bookTitleTb = new TextBlock
        {
            Text = book.TitleSa,
            FontFamily = UiHelpers.DevaFont,
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Text,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 260
        };
        var chapTitleTb = new TextBlock
        {
            Text = chapTitle,
            FontFamily = UiHelpers.DevaFont,
            FontSize = 12,
            Foreground = pal.Accent,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 260
        };
        _readerPaletteUpdaters.Add(p =>
        {
            bookTitleTb.Foreground = p.Text;
            chapTitleTb.Foreground = p.Accent;
        });
        titleStack.Children.Add(bookTitleTb);
        titleStack.Children.Add(chapTitleTb);
        leftGroup.Children.Add(titleStack);
        DockPanel.SetDock(leftGroup, Dock.Left);
        topDock.Children.Add(leftGroup);

        var rightGroup = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        // Bordered View group: label + Moola/Bhashya/(Teeka)/(Side).
        var viewRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var viewLabel = new TextBlock
        {
            Text = L.T("दृश्यम्", "View"),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 11.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = pal.Muted,
            Margin = new Thickness(9, 0, 9, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        viewRow.Children.Add(viewLabel);
        var viewDividers = new List<Border>();
        void AddViewDivider()
        {
            var divider = new Border { Width = 1, Background = pal.Border };
            viewRow.Children.Add(divider);
            viewDividers.Add(divider);
        }

        AddViewDivider();
        _moolaToggleBtn = UiHelpers.CreateGroupToggle(L.T("मूलम्", "Moola"), pal, _state.ShowMoola, () =>
        {
            _state.ShowMoola = !_state.ShowMoola;
            SyncReaderSectionControls();
        });
        viewRow.Children.Add(_moolaToggleBtn);
        _readerPaletteUpdaters.Add(p =>
        {
            if (_moolaToggleBtn is not null) UiHelpers.UpdateGroupToggle(_moolaToggleBtn, p, _state.ShowMoola);
        });

        AddViewDivider();
        _bhashyaToggleBtn = UiHelpers.CreateGroupToggle(L.T("भाष्यम्", "Bhashya"), pal, _state.ShowBhashya, () =>
        {
            _state.ShowBhashya = !_state.ShowBhashya;
            SyncReaderSectionControls();
        });
        viewRow.Children.Add(_bhashyaToggleBtn);
        _readerPaletteUpdaters.Add(p =>
        {
            if (_bhashyaToggleBtn is not null) UiHelpers.UpdateGroupToggle(_bhashyaToggleBtn, p, _state.ShowBhashya);
        });

        if (book.TeekaOptions.Count > 0)
        {
            AddViewDivider();
            _teekaToggleBtn = UiHelpers.CreateGroupToggle(L.T("टीका", "Teeka"), pal, _state.ShowTeeka, () =>
            {
                _state.ShowTeeka = !_state.ShowTeeka;
                SyncReaderSectionControls();
            });
            viewRow.Children.Add(_teekaToggleBtn);
            _readerPaletteUpdaters.Add(p =>
            {
                if (_teekaToggleBtn is not null) UiHelpers.UpdateGroupToggle(_teekaToggleBtn, p, _state.ShowTeeka);
            });

            AddViewDivider();
            _sideToggleBtn = UiHelpers.CreateGroupToggle(L.T("पार्श्वे", "Side"), pal, _state.SideBySide, () =>
            {
                _state.SideBySide = !_state.SideBySide;
                SyncReaderSectionControls();
            });
            viewRow.Children.Add(_sideToggleBtn);
            _readerPaletteUpdaters.Add(p =>
            {
                if (_sideToggleBtn is not null) UiHelpers.UpdateGroupToggle(_sideToggleBtn, p, _state.SideBySide);
            });
        }

        var viewGroup = new Border
        {
            Height = 28,
            Background = pal.Bg,
            BorderBrush = pal.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Margin = new Thickness(0, 0, 8, 0),
            Child = viewRow
        };
        _readerPaletteUpdaters.Add(p =>
        {
            viewGroup.Background = p.Bg;
            viewGroup.BorderBrush = p.Border;
            viewLabel.Foreground = p.Muted;
            foreach (var divider in viewDividers) divider.Background = p.Border;
        });
        rightGroup.Children.Add(viewGroup);

        var srchBtn = UiHelpers.CreatePillButton("🔍", pal, active: false);
        srchBtn.Margin = new Thickness(0, 0, 6, 0);
        srchBtn.ToolTip = L.T("अन्वेषणम् (Ctrl+F)", "Search (Ctrl+F)");
        srchBtn.Click += (_, _) => OpenSearchDialog();
        _readerPaletteUpdaters.Add(p => UiHelpers.UpdatePillButton(srchBtn, null, p, active: false));
        rightGroup.Children.Add(srchBtn);

        var refBtn = UiHelpers.CreatePillButton("⧉", pal, active: false);
        refBtn.Margin = new Thickness(0, 0, 6, 0);
        refBtn.ToolTip = L.T("नूतनगवाक्षः (Ctrl+N)", "New window (Ctrl+N)");
        refBtn.Click += (_, _) => _app.OpenNewMainWindow();
        _readerPaletteUpdaters.Add(p => UiHelpers.UpdatePillButton(refBtn, null, p, active: false));
        rightGroup.Children.Add(refBtn);

        var aaBtn = UiHelpers.CreatePillButton(L.T("अआ", "Aa"), pal, active: true, weight: FontWeights.Bold);
        aaBtn.ToolTip = L.T("प्रदर्शनम्", "Display");
        aaBtn.Click += (_, _) =>
        {
            _showAaPanel = !_showAaPanel;
            RenderAaPopover(CurrentPalette);
        };
        _readerPaletteUpdaters.Add(p => UiHelpers.UpdatePillButton(aaBtn, null, p, active: true));
        rightGroup.Children.Add(aaBtn);

        DockPanel.SetDock(rightGroup, Dock.Right);
        topDock.Children.Add(rightGroup);

        var topbar = new Border
        {
            Background = pal.Card,
            BorderBrush = pal.Border,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(14, 9, 14, 9),
            Child = topDock
        };
        _readerPaletteUpdaters.Add(p =>
        {
            topbar.Background = p.Card;
            topbar.BorderBrush = p.Border;
        });
        DockPanel.SetDock(topbar, Dock.Top);
        root.Children.Add(topbar);

        // Left TOC Pane (280px) - kept alive & toggled via Visibility
        var tocDock = new DockPanel();
        var tocTop = new StackPanel { Orientation = Orientation.Vertical };

        var tocHeaderText = new TextBlock
        {
            Text = L.T("विषयसूची", "Contents"),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Accent,
            Margin = new Thickness(0, 0, 0, 8)
        };
        _readerPaletteUpdaters.Add(p => tocHeaderText.Foreground = p.Accent);
        tocTop.Children.Add(tocHeaderText);

        // Chapter Row: the unit's letter pinned at the left, and one box per
        // chapter beside it — the letter never scrolls away.
        var chapterUnit = SanskritFormat.DivisionTerms(book.Id, book.Collection).Singular;
        var chapRow = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 4) };
        var chapLetter = new TextBlock
        {
            Text = PaneLabels.Letter(chapterUnit),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Accent,
            Width = 26,
            VerticalAlignment = VerticalAlignment.Center
        };
        _readerPaletteUpdaters.Add(p => chapLetter.Foreground = p.Accent);
        DockPanel.SetDock(chapLetter, Dock.Left);
        chapRow.Children.Add(chapLetter);

        var chapScroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(0, 0, 0, 2)
        };
        var chapStack = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var ch in _state.Chapters)
        {
            bool active = ch.Number == _state.ActiveChapterNum;
            var chBtn = UiHelpers.CreatePillButton(
                L.Num(ch.Number),
                pal,
                active: active,
                fontSize: 11.5,
                weight: FontWeights.SemiBold,
                padding: new Thickness(0, 0, 0, 0),
                cornerRadius: new CornerRadius(6));
            chBtn.Width = 28;
            chBtn.Height = 26;
            chBtn.Margin = new Thickness(0, 0, 4, 0);
            var num = ch.Number;
            chBtn.Click += (_, _) =>
            {
                int flat = _state.FlatIndexOfChapter(num);
                if (flat < 0) return;
                _state.SelectFlatEntry(flat);
                RenderAll();
            };
            _readerPaletteUpdaters.Add(p => UiHelpers.UpdatePillButton(chBtn, null, p, active: num == _state.ActiveChapterNum));
            _chapterPillBtns.Add((num, chBtn));
            chapStack.Children.Add(chBtn);
        }
        chapScroll.Content = chapStack;
        chapRow.Children.Add(chapScroll);
        tocTop.Children.Add(chapRow);

        // Section Row: the unit's letter (a pāda, a brāhmaṇa, a khaṇḍa) and one
        // box per section — its number, as the grantha names it.
        var secRow = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 4) };
        _sectionLetter = new TextBlock
        {
            FontFamily = UiHelpers.DevaFont,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Accent,
            Width = 26,
            VerticalAlignment = VerticalAlignment.Center
        };
        _readerPaletteUpdaters.Add(p => { if (_sectionLetter is not null) _sectionLetter.Foreground = p.Accent; });
        DockPanel.SetDock(_sectionLetter, Dock.Left);
        secRow.Children.Add(_sectionLetter);
        _padaScroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(0, 0, 0, 2),
            Visibility = _state.Padas.Count > 1 ? Visibility.Visible : Visibility.Collapsed
        };
        _padaStack = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var pada in _state.Padas)
        {
            BuildPadaPill(pada, pal);
        }
        _padaScroll.Content = _padaStack;
        secRow.Children.Add(_padaScroll);
        tocTop.Children.Add(secRow);
        _readerPaletteUpdaters.Add(_ => RefreshPadaPills());

        var tocDivider = new Border
        {
            Height = 1,
            Background = pal.Border,
            Margin = new Thickness(0, 2, 0, 6)
        };
        _readerPaletteUpdaters.Add(p => tocDivider.Background = p.Border);
        tocTop.Children.Add(tocDivider);

        DockPanel.SetDock(tocTop, Dock.Top);
        tocDock.Children.Add(tocTop);

        // The caption: the verse being read, named under its grid — the one
        // place the pane keeps words rather than numbers.
        _captionAdhikarana = new TextBlock
        {
            FontFamily = UiHelpers.DevaFont,
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Accent,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        _captionHeading = new TextBlock
        {
            FontFamily = UiHelpers.DevaFont,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Text,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        _captionMoola = new TextBlock
        {
            FontFamily = UiHelpers.DevaFont,
            FontSize = 11,
            Foreground = pal.Muted,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        _readerPaletteUpdaters.Add(p =>
        {
            if (_captionAdhikarana is not null) _captionAdhikarana.Foreground = p.Accent;
            if (_captionHeading is not null) _captionHeading.Foreground = p.Text;
            if (_captionMoola is not null) _captionMoola.Foreground = p.Muted;
        });
        var caption = new StackPanel { Orientation = Orientation.Vertical };
        caption.Children.Add(_captionAdhikarana);
        caption.Children.Add(_captionHeading);
        caption.Children.Add(_captionMoola);
        var captionBorder = new Border
        {
            BorderBrush = pal.Border,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 6, 0, 0),
            Margin = new Thickness(0, 6, 0, 0),
            Child = caption
        };
        _readerPaletteUpdaters.Add(p => captionBorder.BorderBrush = p.Border);
        DockPanel.SetDock(captionBorder, Dock.Bottom);
        tocDock.Children.Add(captionBorder);

        // The section's adhikaraṇas: a sūtra text is read by them, and the grid
        // cannot show them. A grantha with none leaves the room empty.
        _adhikaranaPanel = new StackPanel { Orientation = Orientation.Vertical };
        var adhScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = 160,
            Content = _adhikaranaPanel
        };
        var adhHead = new TextBlock
        {
            Text = L.T("अधिकरणानि", "Adhikaraṇas"),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = pal.Muted,
            Margin = new Thickness(0, 0, 0, 2)
        };
        _readerPaletteUpdaters.Add(p => adhHead.Foreground = p.Muted);
        var adhBlock = new StackPanel { Orientation = Orientation.Vertical };
        adhBlock.Children.Add(adhHead);
        adhBlock.Children.Add(adhScroll);
        _adhikaranaBlock = new Border
        {
            BorderBrush = pal.Border,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 6, 0, 0),
            Visibility = Visibility.Collapsed,
            Child = adhBlock
        };
        _readerPaletteUpdaters.Add(p => { if (_adhikaranaBlock is not null) _adhikaranaBlock.BorderBrush = p.Border; });
        DockPanel.SetDock(_adhikaranaBlock, Dock.Bottom);
        tocDock.Children.Add(_adhikaranaBlock);

        // The verses: their letter and the section's name as a sub-head, and the
        // numbers in a grid below — the numbers scroll, the letter stays.
        _verseLetter = new TextBlock
        {
            FontFamily = UiHelpers.DevaFont,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Accent,
            Width = 26,
            VerticalAlignment = VerticalAlignment.Center
        };
        _verseSection = new TextBlock
        {
            FontFamily = UiHelpers.DevaFont,
            FontSize = 11.5,
            Foreground = pal.Muted,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        _readerPaletteUpdaters.Add(p =>
        {
            if (_verseLetter is not null) _verseLetter.Foreground = p.Accent;
            if (_verseSection is not null) _verseSection.Foreground = p.Muted;
        });
        var verseHead = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        verseHead.Children.Add(_verseLetter);
        verseHead.Children.Add(_verseSection);
        DockPanel.SetDock(verseHead, Dock.Top);
        tocDock.Children.Add(verseHead);

        _tocGridPanel = new WrapPanel { Orientation = Orientation.Horizontal };
        var gridScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = _tocGridPanel
        };
        tocDock.Children.Add(gridScroll);

        _tocPane = new Border
        {
            Width = _state.PaneWidth,
            Background = pal.Card,
            BorderBrush = pal.Border,
            BorderThickness = new Thickness(0, 0, 1, 0),
            Padding = new Thickness(10, 10, 4, 10),
            Visibility = _state.ShowToc ? Visibility.Visible : Visibility.Collapsed,
            Child = tocDock
        };
        _readerPaletteUpdaters.Add(p =>
        {
            if (_tocPane is not null)
            {
                _tocPane.Background = p.Card;
                _tocPane.BorderBrush = p.Border;
            }
        });
        DockPanel.SetDock(_tocPane, Dock.Left);
        root.Children.Add(_tocPane);

        // The rule between the contents and the page: dragged sideways to widen
        // or narrow the pane. It is the pane's own edge — one line in the
        // middle of a strip wide enough to take hold of — so the two columns
        // keep one seam and the strip answers the pointer over it.
        var seam = new Border
        {
            Width = 1,
            Background = pal.Border,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _tocRule = new Border
        {
            Width = 9,
            Background = Brushes.Transparent,
            Cursor = Cursors.SizeWE,
            ToolTip = L.T("विषयसूची विस्तारः", "Drag to resize the contents"),
            Visibility = _state.ShowToc ? Visibility.Visible : Visibility.Collapsed,
            Child = seam
        };
        _readerPaletteUpdaters.Add(p => seam.Background = p.Border);
        Point? ruleFrom = null;
        double ruleWidth = 0;
        _tocRule.MouseLeftButtonDown += (_, e) =>
        {
            ruleFrom = e.GetPosition(root);
            ruleWidth = _state.PaneWidth;
            _tocRule.CaptureMouse();
            e.Handled = true;
        };
        _tocRule.MouseMove += (_, e) =>
        {
            if (ruleFrom is null) return;
            var at = e.GetPosition(root);
            _state.SetPaneWidth(ruleWidth + (at.X - ruleFrom.Value.X));
            if (_tocPane is not null) _tocPane.Width = _state.PaneWidth;
        };
        _tocRule.MouseLeftButtonUp += (_, e) =>
        {
            ruleFrom = null;
            _tocRule.ReleaseMouseCapture();
            e.Handled = true;
        };
        DockPanel.SetDock(_tocRule, Dock.Left);
        root.Children.Add(_tocRule);

        // Right Reader Workspace
        var workspace = new DockPanel();

        // Teeka Selector Bar
        if (book.TeekaOptions.Count > 0)
        {
            var tkStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var tkPrompt = new TextBlock
            {
                Text = L.T("व्याख्याः :", "Commentaries:"),
                FontFamily = UiHelpers.DevaFont,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = pal.Muted,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            _readerPaletteUpdaters.Add(p => tkPrompt.Foreground = p.Muted);
            tkStack.Children.Add(tkPrompt);

            foreach (var opt in book.TeekaOptions)
            {
                bool active = opt.Id == _state.ActiveTeekaId;
                var optBtn = UiHelpers.CreatePillButton(
                    (active ? "✓ " : "") + opt.NameSa,
                    pal,
                    active: active,
                    solid: active,
                    fontSize: 12.5,
                    weight: FontWeights.SemiBold,
                    padding: new Thickness(12, 5, 12, 5),
                    cornerRadius: new CornerRadius(10));
                optBtn.Margin = new Thickness(0, 0, 8, 0);
                var optId = opt.Id;
                optBtn.Click += (_, _) =>
                {
                    _state.ActiveTeekaId = optId;
                    SyncReaderSectionControls();
                };
                _teekaOptionBtns.Add((opt.Id, opt.NameSa, optBtn));
                tkStack.Children.Add(optBtn);
            }

            var tkScroll = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 0, 9),
                Content = tkStack
            };
            _teekaBar = new Border
            {
                Background = pal.Card,
                BorderBrush = pal.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(18, 8, 18, 1),
                Visibility = _state.ShowTeeka ? Visibility.Visible : Visibility.Collapsed,
                Child = tkScroll
            };
            _readerPaletteUpdaters.Add(p =>
            {
                if (_teekaBar is not null)
                {
                    _teekaBar.Background = p.Card;
                    _teekaBar.BorderBrush = p.Border;
                }
                foreach (var (id, name, btn) in _teekaOptionBtns)
                {
                    bool act = id == _state.ActiveTeekaId;
                    UiHelpers.UpdatePillButton(btn, (act ? "✓ " : "") + name, p, active: act, solid: act);
                }
            });
            DockPanel.SetDock(_teekaBar, Dock.Top);
            workspace.Children.Add(_teekaBar);
        }

        // Pada / Section Bar
        if (_state.Padas.Count > 1 || (!string.IsNullOrEmpty(_state.ActivePada) && (_state.HasPrevSection() || _state.HasNextSection())))
        {
            var secDock = new DockPanel { LastChildFill = false };
            if (!string.IsNullOrEmpty(_state.ActivePada))
            {
                var padaLbl = new TextBlock
                {
                    Text = _state.ActivePada,
                    FontFamily = UiHelpers.DevaFont,
                    FontSize = 12.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = pal.Accent,
                    VerticalAlignment = VerticalAlignment.Center
                };
                _readerPaletteUpdaters.Add(p => padaLbl.Foreground = p.Accent);
                DockPanel.SetDock(padaLbl, Dock.Left);
                secDock.Children.Add(padaLbl);
            }

            var secBtns = new StackPanel { Orientation = Orientation.Horizontal };
            if (_state.HasPrevSection())
            {
                var prevSecBtn = UiHelpers.CreatePillButton(
                    book.Id == "brahmasutra" ? L.T("↑ पूर्वः पादः", "↑ Previous pada") : L.T("↑ पूर्वः विभागः", "↑ Previous section"),
                    pal,
                    active: false,
                    fontSize: 12,
                    weight: FontWeights.Bold);
                prevSecBtn.Margin = new Thickness(0, 0, 8, 0);
                prevSecBtn.Click += (_, _) => { _state.JumpToPrevSection(); RenderAll(); };
                _readerPaletteUpdaters.Add(p => UiHelpers.UpdatePillButton(prevSecBtn, null, p, active: false));
                secBtns.Children.Add(prevSecBtn);
            }
            if (_state.HasNextSection())
            {
                var nextSecBtn = UiHelpers.CreatePillButton(
                    book.Id == "brahmasutra" ? L.T("अग्रिमः पादः ↓", "Next pada ↓") : L.T("अग्रिमः विभागः ↓", "Next section ↓"),
                    pal,
                    active: true,
                    fontSize: 12,
                    weight: FontWeights.Bold);
                nextSecBtn.Click += (_, _) => { _state.JumpToNextSection(); RenderAll(); };
                _readerPaletteUpdaters.Add(p => UiHelpers.UpdatePillButton(nextSecBtn, null, p, active: true));
                secBtns.Children.Add(nextSecBtn);
            }
            DockPanel.SetDock(secBtns, Dock.Right);
            secDock.Children.Add(secBtns);

            var secBar = new Border
            {
                Background = pal.Card,
                BorderBrush = pal.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(18, 6, 18, 6),
                Child = secDock
            };
            _readerPaletteUpdaters.Add(p =>
            {
                secBar.Background = p.Card;
                secBar.BorderBrush = p.Border;
            });
            DockPanel.SetDock(secBar, Dock.Top);
            workspace.Children.Add(secBar);
        }

        // Virtualized Sliced Entries ListBox
        _readerItems = BuildReaderRows(book, cardContext);

        _entriesListBox = CreateVirtualizedListBox(new ReaderItemTemplateSelector());
        _entriesListBox.ItemsSource = _readerItems;
        _entriesListBox.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnReaderScrollChanged));

        // Ignore the ScrollChanged events produced while this fresh list lays out
        // (initial layout / programmatic jump), so only real user scrolling follows.
        _suppressScrollFollow = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => _suppressScrollFollow = false);

        workspace.Children.Add(_entriesListBox);
        root.Children.Add(workspace);

        return root;
    }

    private List<object> BuildReaderRows(BookSummary book, ReaderCardContext ctx)
    {
        var rows = new List<object>(_state.FlatEntries.Count * 2 + _state.Chapters.Count);
        string teekaId = _state.ActiveTeekaId;
        string teekaName = book.TeekaOptions.FirstOrDefault(o => o.Id == teekaId)?.NameSa ?? L.T("टीका", "Teeka");
        string bhashyaTitle = book.ProseLabelSa;

        int currentChapter = int.MinValue;
        for (int flatIndex = 0; flatIndex < _state.FlatEntries.Count; flatIndex++)
        {
            var flat = _state.FlatEntries[flatIndex];
            if (flat.ChapterNumber != currentChapter)
            {
                currentChapter = flat.ChapterNumber;
                string chapterTitle = _state.Chapters.FirstOrDefault(c => c.Number == currentChapter)?.TitleSa ?? "";
                rows.Add(new ReaderChapterHeaderRow(currentChapter, chapterTitle, ctx));
            }

            var entry = flat.Entry;
            string teekaText = entry.Teekas.TryGetValue(teekaId, out var tv) ? tv : entry.Teeka;
            bool showBh = _state.ShowBhashya && !string.IsNullOrEmpty(entry.Bhashya);
            bool showTk = _state.ShowTeeka && !string.IsNullOrEmpty(teekaText);
            bool hasBody = showBh || showTk;

            rows.Add(new ReaderEntryHeaderRow(entry, flat.ChapterNumber, entry.EntryIndex, flatIndex, book, hasBody, ctx));
            if (!hasBody) continue;

            if (_state.SideBySide && showBh && showTk)
            {
                var bhSlices = ctx.GetSlices(flatIndex, "__bh__", entry.Bhashya);
                var tkSlices = ctx.GetSlices(flatIndex, teekaId, teekaText);
                int count = Math.Max(bhSlices.Count, tkSlices.Count);
                for (int r = 0; r < count; r++)
                {
                    var bh = r < bhSlices.Count ? bhSlices[r] : null;
                    var tk = r < tkSlices.Count ? tkSlices[r] : null;
                    rows.Add(new ReaderSplitSliceRow(
                        entry.EntryIndex,
                        flatIndex,
                        bhashyaTitle,
                        bh,
                        IsFirstBhashya: r == 0,
                        IsLastBhashya: r == bhSlices.Count - 1,
                        teekaName,
                        tk,
                        IsFirstTeeka: r == 0,
                        IsLastTeeka: r == tkSlices.Count - 1,
                        ctx));
                }
            }
            else
            {
                if (showBh)
                {
                    var bhSlices = ctx.GetSlices(flatIndex, "__bh__", entry.Bhashya);
                    for (int r = 0; r < bhSlices.Count; r++)
                    {
                        bool isLast = r == bhSlices.Count - 1;
                        rows.Add(new ReaderProseSliceRow(
                            entry.EntryIndex,
                            flatIndex,
                            IsBhashya: true,
                            bhashyaTitle,
                            bhSlices[r],
                            IsFirstInBox: r == 0,
                            IsLastInBox: isLast,
                            HasBottomGap: isLast && showTk,
                            ctx));
                    }
                }
                if (showTk)
                {
                    var tkSlices = ctx.GetSlices(flatIndex, teekaId, teekaText);
                    for (int r = 0; r < tkSlices.Count; r++)
                    {
                        rows.Add(new ReaderProseSliceRow(
                            entry.EntryIndex,
                            flatIndex,
                            IsBhashya: false,
                            teekaName,
                            tkSlices[r],
                            IsFirstInBox: r == 0,
                            IsLastInBox: r == tkSlices.Count - 1,
                            HasBottomGap: false,
                            ctx));
                    }
                }
            }

            rows.Add(new ReaderEntryFooterRow(entry.EntryIndex, flatIndex, ctx));
        }

        if (_state.HasPrevSection() || _state.HasNextSection())
        {
            rows.Add(new ReaderNavFooterItem(book, ctx));
        }
        return rows;
    }

    private void SyncReaderSectionControls()
    {
        var pal = CurrentPalette;
        int anchorFlatIndex = GetTopVisibleEntryIndex();

        if (_moolaToggleBtn is not null) UiHelpers.UpdateGroupToggle(_moolaToggleBtn, pal, _state.ShowMoola);
        if (_bhashyaToggleBtn is not null) UiHelpers.UpdateGroupToggle(_bhashyaToggleBtn, pal, _state.ShowBhashya);
        if (_teekaToggleBtn is not null) UiHelpers.UpdateGroupToggle(_teekaToggleBtn, pal, _state.ShowTeeka);
        if (_sideToggleBtn is not null) UiHelpers.UpdateGroupToggle(_sideToggleBtn, pal, _state.SideBySide);
        if (_teekaBar is not null) _teekaBar.Visibility = _state.ShowTeeka ? Visibility.Visible : Visibility.Collapsed;

        foreach (var (id, name, btn) in _teekaOptionBtns)
        {
            bool act = id == _state.ActiveTeekaId;
            UiHelpers.UpdatePillButton(btn, (act ? "✓ " : "") + name, pal, active: act, solid: act);
        }

        _readerStyle?.UpdateSections(
            _state.ShowMoola,
            _state.ShowBhashya,
            _state.ShowTeeka,
            _state.SideBySide,
            _state.ActiveTeekaId);

        if (_entriesListBox is not null && _state.ActiveBook is { } book && _readerCardContext is not null)
        {
            _readerItems = BuildReaderRows(book, _readerCardContext);
            _entriesListBox.ItemsSource = _readerItems;
            ScrollReaderToEntry(anchorFlatIndex);
        }
    }

    private static ListBox CreateVirtualizedListBox(object templateOrSelector)
    {
        var lb = new ListBox
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            SelectionMode = SelectionMode.Single
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(lb, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(lb, ScrollBarVisibility.Auto);
        ScrollViewer.SetCanContentScroll(lb, true);
        VirtualizingPanel.SetIsVirtualizing(lb, true);
        VirtualizingPanel.SetVirtualizationMode(lb, VirtualizationMode.Recycling);
        VirtualizingPanel.SetScrollUnit(lb, ScrollUnit.Pixel);
        VirtualizingPanel.SetCacheLengthUnit(lb, VirtualizationCacheLengthUnit.Page);
        VirtualizingPanel.SetCacheLength(lb, new VirtualizationCacheLength(0.25, 0.5));

        var lbTemplate = new ControlTemplate(typeof(ListBox));
        var svFactory = new FrameworkElementFactory(typeof(ScrollViewer));
        svFactory.SetValue(Control.PaddingProperty, new Thickness(0));
        svFactory.SetValue(UIElement.FocusableProperty, false);
        svFactory.SetValue(ScrollViewer.CanContentScrollProperty, true);
        svFactory.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        svFactory.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        var itemsFactory = new FrameworkElementFactory(typeof(ItemsPresenter));
        svFactory.AppendChild(itemsFactory);
        lbTemplate.VisualTree = svFactory;
        lb.Template = lbTemplate;

        lb.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));

        var itemStyle = new Style(typeof(ListBoxItem));
        itemStyle.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        itemStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        itemStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        itemStyle.Setters.Add(new Setter(Control.MarginProperty, new Thickness(0)));
        itemStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        itemStyle.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var itemTemplate = new ControlTemplate(typeof(ListBoxItem));
        itemTemplate.VisualTree = new FrameworkElementFactory(typeof(ContentPresenter));
        itemStyle.Setters.Add(new Setter(Control.TemplateProperty, itemTemplate));
        lb.ItemContainerStyle = itemStyle;

        if (templateOrSelector is DataTemplateSelector selector)
        {
            lb.ItemTemplateSelector = selector;
        }
        else if (templateOrSelector is Type elementType)
        {
            var dt = new DataTemplate { VisualTree = new FrameworkElementFactory(elementType) };
            lb.ItemTemplate = dt;
        }

        return lb;
    }

    private void NavigateInReader(Action navigate)
    {
        int prevChap = _state.ActiveChapterNum;
        string prevPada = _state.ActivePada;
        navigate();
        if (_state.ActiveChapterNum == prevChap && _state.ActivePada == prevPada)
        {
            UpdateActiveEntryHighlight(_state.ActiveFlatIndex);
        }
        else
        {
            RenderAll();
        }
    }

    private void UpdateActiveEntryHighlight(int newIdx)
    {
        _readerStyle?.SetActiveEntryIndex(newIdx);
    }

    private void RenderAaPopover(WpfPalette pal)
    {
        if (!_showAaPanel)
        {
            AaPopoverHost.Visibility = Visibility.Collapsed;
            AaOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        bool needsWarmthRow = _state.Prefs.ThemeMode == "sepia";
        if (_aaCard is not null && AaPopoverHost.Children.Count > 0 && _aaHasWarmthRow == needsWarmthRow)
        {
            SyncAaPopoverValues(pal);
            AaPopoverHost.Visibility = Visibility.Visible;
            AaOverlay.Visibility = Visibility.Visible;
            return;
        }

        AaPopoverHost.Children.Clear();
        _aaLangBtns.Clear();
        _aaThemeBtns.Clear();
        _warmthLabel = null;
        _warmthSlider = null;
        _warmthReset = null;
        _fontReset = null;
        _lineReset = null;
        _aaHasWarmthRow = needsWarmthRow;

        var stack = new StackPanel { Orientation = Orientation.Vertical };

        var hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        _aaTitleText = new TextBlock
        {
            Text = L.T("प्रदर्शनम्", "Display"),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Text,
            VerticalAlignment = VerticalAlignment.Center
        };
        DockPanel.SetDock(_aaTitleText, Dock.Left);
        _aaCloseBtn = UiHelpers.CreatePillButton("✕", pal, active: false);
        _aaCloseBtn.ToolTip = L.T("पिदधातु", "Close");
        _aaCloseBtn.Click += (_, _) =>
        {
            _showAaPanel = false;
            RenderAaPopover(CurrentPalette);
        };
        DockPanel.SetDock(_aaCloseBtn, Dock.Right);
        hdr.Children.Add(_aaCloseBtn);
        hdr.Children.Add(_aaTitleText);
        stack.Children.Add(hdr);

        // Language row
        var langStack = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 12) };
        langStack.Children.Add(new TextBlock
        {
            Text = L.T("भाषा", "Language"),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = pal.Muted,
            Margin = new Thickness(0, 0, 0, 5)
        });
        var langGrid = new UniformGrid { Columns = 2 };
        foreach (var language in new[] { UiLanguage.Sa, UiLanguage.En })
        {
            bool active = _state.Language == language;
            string label = language == UiLanguage.Sa
                ? L.T("संस्कृतम्", "Sanskrit")
                : "English";
            var langBtn = UiHelpers.CreatePillButton(label, pal, active: active, solid: active, fontSize: 12.5, weight: FontWeights.SemiBold);
            langBtn.Margin = new Thickness(0, 0, 4, 0);
            var captured = language;
            langBtn.Click += (_, _) => _state.SetLanguage(captured);
            _aaLangBtns.Add((L.PrefValue(language), langBtn));
            langGrid.Children.Add(langBtn);
        }
        langStack.Children.Add(langGrid);
        stack.Children.Add(langStack);

        // Theme buttons
        var themeGrid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 12) };
        foreach (var (lbl, mode) in new[]
                 {
                     (L.T("स्वतः", "System"), "system"),
                     (L.T("पत्रम्", "Sepia"), "sepia"),
                     (L.T("शुक्लम्", "Light"), "light"),
                     (L.T("रात्रिः", "Dark"), "dark")
                 })
        {
            bool active = _state.Prefs.ThemeMode == mode;
            var btn = UiHelpers.CreatePillButton(lbl, pal, active: active, solid: active, fontSize: 12.5, weight: FontWeights.SemiBold);
            btn.Margin = new Thickness(0, 0, 4, 0);
            var m = mode;
            btn.Click += (_, _) => ApplyThemeModeChange(m);
            _aaThemeBtns.Add((mode, btn));
            themeGrid.Children.Add(btn);
        }
        stack.Children.Add(themeGrid);

        // The page's face: the bundled serif, or the device's own Devanagari.
        var faceStack = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 12) };
        faceStack.Children.Add(new TextBlock
        {
            Text = L.T("अक्षर-वंशः", "Typeface"),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = pal.Muted,
            Margin = new Thickness(0, 0, 0, 5)
        });
        var faceGrid = new UniformGrid { Columns = 2 };
        foreach (var (lbl, grantha) in new[]
                 {
                     (L.T("ग्रन्थाक्षरम्", "Grantha serif"), true),
                     (L.T("यन्त्राक्षरम्", "Device face"), false)
                 })
        {
            bool active = _state.Prefs.GranthaFont == grantha;
            var btn = UiHelpers.CreatePillButton(lbl, pal, active: active, solid: active, fontSize: 12.5, weight: FontWeights.SemiBold);
            btn.Margin = new Thickness(0, 0, 4, 0);
            bool on = grantha;
            btn.Click += (_, _) => ApplyGranthaFont(on);
            faceGrid.Children.Add(btn);
        }
        faceStack.Children.Add(faceGrid);
        // A line in the chosen face, so the difference is seen as it is chosen.
        faceStack.Children.Add(new TextBlock
        {
            Text = "ब्रह्मसत्यं जगन्मिथ्या जीवो ब्रह्मैव नापरः ॥",
            FontFamily = UiHelpers.DevaFont,
            FontSize = _state.Prefs.FontSize * 0.8,
            Foreground = pal.Text,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 8, 0, 0)
        });
        stack.Children.Add(faceStack);

        // Sepia Warmth
        if (needsWarmthRow)
        {
            _warmthLabel = new TextBlock
            {
                Text = $"{L.T("पत्रोष्णता", "Sepia warmth")} : {L.Num((int)Math.Round(_state.Prefs.SepiaWarmth * 100))}%",
                FontFamily = UiHelpers.DevaFont,
                FontSize = 12,
                Foreground = pal.Muted,
                Margin = new Thickness(0, 0, 0, 4)
            };
            _warmthSlider = new Slider
            {
                Minimum = 0,
                Maximum = 1,
                SmallChange = 0.05,
                LargeChange = 0.1,
                TickFrequency = 0.05,
                IsSnapToTickEnabled = true,
                Value = _state.Prefs.SepiaWarmth,
                Margin = new Thickness(0, 0, 0, 12)
            };
            _warmthSlider.ValueChanged += (_, e) =>
            {
                if (_syncingAaUi) return;
                _state.Prefs.SepiaWarmth = e.NewValue;
                ScheduleSavePrefs();
                var nextPal = CurrentPalette;
                if (_state.ActiveBook is not null && _readerStyle is not null)
                {
                    ApplyReaderPalette(nextPal);
                    SyncAaPopoverValues(nextPal);
                }
                else
                {
                    WpfPalette.ApplyScrollBrushes(nextPal);
                    RootGrid.Background = nextPal.Bg;
                    ContentHost.Children.Clear();
                    ContentHost.Children.Add(BuildLibraryView(nextPal));
                    SyncAaPopoverValues(nextPal);
                }
            };
            _warmthReset = CreateAaResetGlyph(pal,
                L.T("पत्रोष्णतां ५०% इति पुनःस्थापय", "Reset sepia warmth to 50%"),
                () => { if (_warmthSlider is not null) _warmthSlider.Value = 0.5; });
            var warmthRow = new StackPanel { Orientation = Orientation.Horizontal };
            warmthRow.Children.Add(_warmthLabel);
            warmthRow.Children.Add(_warmthReset);
            stack.Children.Add(warmthRow);
            stack.Children.Add(_warmthSlider);
        }

        // Interface scale is independent of the scripture's text size.
        var scaleLabel = new TextBlock
        {
            Text = $"{L.T("अन्तरफलकप्रमाणम्", "Interface size")} : {L.Num((int)Math.Round(_state.Prefs.UiScale * 100))}%",
            FontFamily = UiHelpers.DevaFont,
            FontSize = 12,
            Foreground = pal.Muted,
            Margin = new Thickness(0, 0, 0, 4)
        };
        var scaleSlider = new Slider
        {
            Minimum = 0.8, Maximum = 1.4, SmallChange = 0.05,
            TickFrequency = 0.05, IsSnapToTickEnabled = true,
            Value = _state.Prefs.UiScale, Margin = new Thickness(0, 0, 0, 12)
        };
        scaleSlider.ValueChanged += (_, e) =>
        {
            _state.Prefs.UiScale = e.NewValue;
            RootGrid.LayoutTransform = new ScaleTransform(e.NewValue, e.NewValue);
            scaleLabel.Text = $"{L.T("अन्तरफलकप्रमाणम्", "Interface size")} : {L.Num((int)Math.Round(e.NewValue * 100))}%";
            ScheduleSavePrefs();
        };
        stack.Children.Add(scaleLabel);
        stack.Children.Add(scaleSlider);

        // Font Size
        _fontLabel = new TextBlock
        {
            Text = $"{L.T("अक्षरप्रमाणम्", "Text size")} : {L.Num((int)Math.Round(_state.Prefs.FontSize))}",
            FontFamily = UiHelpers.DevaFont,
            FontSize = 12,
            Foreground = pal.Muted,
            Margin = new Thickness(0, 0, 0, 4)
        };
        _fontSlider = new Slider
        {
            Minimum = 14,
            Maximum = 30,
            SmallChange = 1,
            LargeChange = 2,
            TickFrequency = 1,
            IsSnapToTickEnabled = true,
            Value = _state.Prefs.FontSize,
            Margin = new Thickness(0, 0, 0, 12)
        };
        _fontSlider.ValueChanged += (_, e) =>
        {
            if (_syncingAaUi) return;
            _state.Prefs.FontSize = e.NewValue;
            ScheduleSavePrefs();
            UpdateAaResetGlyphs();
            ApplyTypographyChange();
        };
        _fontReset = CreateAaResetGlyph(pal,
            L.T("अक्षरप्रमाणं १९ इति पुनःस्थापय", "Reset text size to 19"),
            () => { if (_fontSlider is not null) _fontSlider.Value = 19; });
        var fontRow = new StackPanel { Orientation = Orientation.Horizontal };
        fontRow.Children.Add(_fontLabel);
        fontRow.Children.Add(_fontReset);
        stack.Children.Add(fontRow);
        stack.Children.Add(_fontSlider);

        // Line Spacing
        _lineLabel = new TextBlock
        {
            Text = $"{L.T("पङ्क्त्यन्तरम्", "Line spacing")} : {L.Num((int)Math.Round(_state.Prefs.LineSpacing))}",
            FontFamily = UiHelpers.DevaFont,
            FontSize = 12,
            Foreground = pal.Muted,
            Margin = new Thickness(0, 0, 0, 4)
        };
        _lineSlider = new Slider
        {
            Minimum = 2,
            Maximum = 14,
            SmallChange = 1,
            LargeChange = 2,
            TickFrequency = 1,
            IsSnapToTickEnabled = true,
            Value = _state.Prefs.LineSpacing
        };
        _lineSlider.ValueChanged += (_, e) =>
        {
            if (_syncingAaUi) return;
            _state.Prefs.LineSpacing = e.NewValue;
            ScheduleSavePrefs();
            UpdateAaResetGlyphs();
            ApplyTypographyChange();
        };
        _lineReset = CreateAaResetGlyph(pal,
            L.T("पङ्क्त्यन्तरं ६ इति पुनःस्थापय", "Reset line spacing to 6"),
            () => { if (_lineSlider is not null) _lineSlider.Value = 6; });
        var lineRow = new StackPanel { Orientation = Orientation.Horizontal };
        lineRow.Children.Add(_lineLabel);
        lineRow.Children.Add(_lineReset);
        stack.Children.Add(lineRow);
        stack.Children.Add(_lineSlider);
        UpdateAaResetGlyphs();

        _aaCard = new Border
        {
            Width = 340,
            Background = pal.Card,
            BorderBrush = pal.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(16),
            Effect = new DropShadowEffect { Color = Colors.Black, Opacity = 0.25, BlurRadius = 16, ShadowDepth = 6, Direction = 270 },
            Child = stack
        };

        AaPopoverHost.Children.Add(_aaCard);
        AaPopoverHost.Visibility = Visibility.Visible;
        AaOverlay.Visibility = Visibility.Visible;
    }

    /// The clockwise reset circle beside a numeric display value, as on
    /// Android and macOS: dimmed and inactive while the value is the
    /// default, one click restores it (2026-12-14).
    private Button CreateAaResetGlyph(WpfPalette pal, string toolTip, Action onReset)
    {
        var glyph = new TextBlock
        {
            Text = "\u21BB",
            FontFamily = new FontFamily("Segoe UI Symbol, Segoe UI"),
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = pal.Muted,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var btn = UiHelpers.CreatePlainButton(glyph);
        btn.Width = 22;
        btn.Height = 22;
        btn.VerticalContentAlignment = VerticalAlignment.Center;
        btn.ToolTip = toolTip;
        btn.Click += (_, _) => onReset();
        return btn;
    }

    private static void SyncAaResetGlyph(Button? btn, bool atDefault)
    {
        if (btn is null) return;
        btn.IsEnabled = !atDefault;
        btn.Opacity = atDefault ? 0.35 : 1.0;
    }

    private void UpdateAaResetGlyphs()
    {
        SyncAaResetGlyph(_warmthReset, Math.Abs(_state.Prefs.SepiaWarmth - 0.5) <= 0.001);
        SyncAaResetGlyph(_fontReset, Math.Abs(_state.Prefs.FontSize - 19) <= 0.01);
        SyncAaResetGlyph(_lineReset, Math.Abs(_state.Prefs.LineSpacing - 6) <= 0.01);
    }

    private void SyncAaPopoverValues(WpfPalette pal)
    {
        if (_aaCard is null) return;
        _syncingAaUi = true;
        try
        {
            _aaCard.Background = pal.Card;
            _aaCard.BorderBrush = pal.Border;
            if (_aaTitleText is not null)
            {
                _aaTitleText.Foreground = pal.Text;
                _aaTitleText.Text = L.T("प्रदर्शनम्", "Display");
            }
            if (_aaCloseBtn is not null) UiHelpers.UpdatePillButton(_aaCloseBtn, null, pal, active: false);
            foreach (var (code, btn) in _aaLangBtns)
            {
                bool active = L.PrefValue(_state.Language) == code;
                UiHelpers.UpdatePillButton(btn, null, pal, active: active, solid: active);
            }
            foreach (var (mode, btn) in _aaThemeBtns)
            {
                bool active = _state.Prefs.ThemeMode == mode;
                UiHelpers.UpdatePillButton(btn, null, pal, active: active, solid: active);
            }
            if (_warmthLabel is not null)
            {
                _warmthLabel.Foreground = pal.Muted;
                _warmthLabel.Text = $"{L.T("पत्रोष्णता", "Sepia warmth")} : {L.Num((int)Math.Round(_state.Prefs.SepiaWarmth * 100))}%";
            }
            if (_warmthSlider is not null) _warmthSlider.Value = _state.Prefs.SepiaWarmth;
            if (_fontLabel is not null)
            {
                _fontLabel.Foreground = pal.Muted;
                _fontLabel.Text = $"{L.T("अक्षरप्रमाणम्", "Text size")} : {L.Num((int)Math.Round(_state.Prefs.FontSize))}";
            }
            if (_fontSlider is not null) _fontSlider.Value = _state.Prefs.FontSize;
            if (_lineLabel is not null)
            {
                _lineLabel.Foreground = pal.Muted;
                _lineLabel.Text = $"{L.T("पङ्क्त्यन्तरम्", "Line spacing")} : {L.Num((int)Math.Round(_state.Prefs.LineSpacing))}";
            }
            if (_lineSlider is not null) _lineSlider.Value = _state.Prefs.LineSpacing;
            foreach (var resetBtn in new[] { _warmthReset, _fontReset, _lineReset })
            {
                if (resetBtn?.Content is TextBlock glyph) glyph.Foreground = pal.Muted;
            }
            UpdateAaResetGlyphs();
        }
        finally
        {
            _syncingAaUi = false;
        }
    }

    private void RenderTour()
    {
        TourOverlayHost.Children.Clear();
        var steps = TourSteps();
        if (_state.TourStep is not int step || step < 0 || step >= steps.Length)
        {
            TourOverlayHost.Visibility = Visibility.Collapsed;
            return;
        }

        var pal = CurrentPalette;
        var info = steps[step];
        bool isLast = step + 1 >= steps.Length;
        string pointer = (step == 0 || step == 5) ? "← " : "↑ ";

        var overlayGrid = new Grid();
        var backdrop = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(107, 0, 0, 0)),
            Cursor = Cursors.Arrow
        };
        backdrop.MouseLeftButtonUp += (_, _) =>
        {
            _state.NextTourStep();
            UpdateAfterTourStepChanged();
        };
        overlayGrid.Children.Add(backdrop);

        var cardStack = new StackPanel { Orientation = Orientation.Vertical };

        var topHdr = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var stepText = new TextBlock
        {
            Text = $"{pointer}{L.Num(step + 1)} / {L.Num(steps.Length)}",
            FontFamily = UiHelpers.DevaFont,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Accent,
            VerticalAlignment = VerticalAlignment.Center
        };
        DockPanel.SetDock(stepText, Dock.Left);
        var skipBtn = UiHelpers.CreatePillButton(L.T("त्यजतु", "Skip"), pal, active: false, fontSize: 12.5, weight: FontWeights.SemiBold);
        skipBtn.Click += (_, _) =>
        {
            _state.SkipTour();
            UpdateAfterTourStepChanged();
        };
        DockPanel.SetDock(skipBtn, Dock.Right);
        topHdr.Children.Add(skipBtn);
        topHdr.Children.Add(stepText);
        cardStack.Children.Add(topHdr);

        cardStack.Children.Add(new TextBlock
        {
            Text = info.Title,
            FontFamily = UiHelpers.DevaFont,
            FontSize = 19,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Accent,
            Margin = new Thickness(0, 0, 0, 10)
        });

        cardStack.Children.Add(new TextBlock
        {
            Text = info.Desc,
            FontFamily = UiHelpers.DevaFont,
            FontSize = 15,
            Foreground = pal.Text,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12)
        });

        var navRow = new DockPanel { LastChildFill = false };
        if (step > 0)
        {
            var prevBtn = UiHelpers.CreatePillButton(L.T("← पूर्वम्", "← Back"), pal, active: true, solid: true, fontSize: 13.5, weight: FontWeights.Bold);
            prevBtn.Click += (_, _) =>
            {
                _state.PrevTourStep();
                UpdateAfterTourStepChanged();
            };
            DockPanel.SetDock(prevBtn, Dock.Left);
            navRow.Children.Add(prevBtn);
        }
        var nextBtn = UiHelpers.CreatePillButton(
            isLast ? L.T("समाप्तम् ✓", "Done ✓") : L.T("अग्रिमम् →", "Next →"),
            pal, active: true, solid: true, fontSize: 13.5, weight: FontWeights.Bold);
        nextBtn.Click += (_, _) =>
        {
            _state.NextTourStep();
            UpdateAfterTourStepChanged();
        };
        DockPanel.SetDock(nextBtn, Dock.Right);
        navRow.Children.Add(nextBtn);
        cardStack.Children.Add(navRow);

        var (hAlign, vAlign, margin) = step switch
        {
            0 => (HorizontalAlignment.Left, VerticalAlignment.Top, new Thickness(260, 72, 0, 0)),
            1 => (HorizontalAlignment.Right, VerticalAlignment.Top, new Thickness(0, 56, 185, 0)),
            2 => (HorizontalAlignment.Right, VerticalAlignment.Top, new Thickness(0, 56, 16, 0)),
            3 => (HorizontalAlignment.Left, VerticalAlignment.Top, new Thickness(268, 280, 0, 0)),
            4 => (HorizontalAlignment.Right, VerticalAlignment.Top, new Thickness(0, 56, 260, 0)),
            _ => (HorizontalAlignment.Left, VerticalAlignment.Bottom, new Thickness(260, 0, 0, 48))
        };

        var card = new Border
        {
            Width = 420,
            HorizontalAlignment = hAlign,
            VerticalAlignment = vAlign,
            Margin = margin,
            Background = pal.Card,
            BorderBrush = pal.Accent,
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(20),
            Cursor = Cursors.Arrow,
            Effect = new DropShadowEffect { Color = Colors.Black, Opacity = 0.35, BlurRadius = 20, ShadowDepth = 8, Direction = 270 },
            Child = cardStack
        };

        overlayGrid.Children.Add(card);
        TourOverlayHost.Children.Add(overlayGrid);
        TourOverlayHost.Visibility = Visibility.Visible;
    }
}
