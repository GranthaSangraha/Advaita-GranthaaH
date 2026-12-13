using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AdvaitaGranthaaH.Core;

namespace AdvaitaGranthaaH.Wpf;

internal sealed class ReaderStyleState
{
    public WpfPalette Palette { get; private set; }
    public double FontSize { get; private set; }
    public double LineSpacing { get; private set; }
    public bool ShowMoola { get; private set; }
    public bool ShowBhashya { get; private set; }
    public bool ShowTeeka { get; private set; }
    public bool SideBySide { get; private set; }
    public string ActiveTeekaId { get; private set; }
    public int ActiveEntryIndex { get; private set; }

    public event Action? AppearanceChanged;
    public event Action<int>? ActiveEntryChanged;

    public ReaderStyleState(
        WpfPalette palette,
        double fontSize,
        double lineSpacing,
        bool showMoola,
        bool showBhashya,
        bool showTeeka,
        bool sideBySide,
        string activeTeekaId,
        int activeEntryIndex)
    {
        Palette = palette;
        FontSize = fontSize;
        LineSpacing = lineSpacing;
        ShowMoola = showMoola;
        ShowBhashya = showBhashya;
        ShowTeeka = showTeeka;
        SideBySide = sideBySide;
        ActiveTeekaId = activeTeekaId;
        ActiveEntryIndex = activeEntryIndex;
    }

    public void UpdatePalette(WpfPalette palette)
    {
        Palette = palette;
        AppearanceChanged?.Invoke();
    }

    public void UpdateTypography(double fontSize, double lineSpacing)
    {
        if (Math.Abs(FontSize - fontSize) < 0.01 && Math.Abs(LineSpacing - lineSpacing) < 0.01) return;
        FontSize = fontSize;
        LineSpacing = lineSpacing;
        AppearanceChanged?.Invoke();
    }

    public void UpdateSections(bool showMoola, bool showBhashya, bool showTeeka, bool sideBySide, string activeTeekaId)
    {
        ShowMoola = showMoola;
        ShowBhashya = showBhashya;
        ShowTeeka = showTeeka;
        SideBySide = sideBySide;
        ActiveTeekaId = activeTeekaId;
    }

    public void SetActiveEntryIndex(int entryIndex)
    {
        if (ActiveEntryIndex == entryIndex) return;
        ActiveEntryIndex = entryIndex;
        ActiveEntryChanged?.Invoke(entryIndex);
    }
}

internal sealed class ReaderCardContext
{
    public required AppState State { get; init; }
    public required ReaderStyleState Style { get; init; }
    public required Action<Action> NavigateInReader { get; init; }
    public required Action<string> ShowToast { get; init; }
    public required Action JumpPrevSection { get; init; }
    public required Action JumpNextSection { get; init; }

    private readonly Dictionary<(int FlatIndex, string Key), IReadOnlyList<ProseSlice>> _sliceCache = new();

    public IReadOnlyList<ProseSlice> GetSlices(int flatIndex, string key, string text)
    {
        var cacheKey = (flatIndex, key);
        if (_sliceCache.TryGetValue(cacheKey, out var cached)) return cached;
        var built = ProseSlicer.Slice(text, maxCharsPerSlice: 1600);
        _sliceCache[cacheKey] = built;
        return built;
    }
}

internal sealed record ProseSlice(IReadOnlyList<string> Paragraphs);

internal static class ProseSlicer
{
    public static IReadOnlyList<ProseSlice> Slice(string text, int maxCharsPerSlice = 1600)
    {
        var slices = AdvaitaGranthaaH.Core.ProseSlicer.Slice(text, maxCharsPerSlice);
        return slices.Select(s => new AdvaitaGranthaaH.Wpf.ProseSlice(s.Paragraphs)).ToList();
    }
}

internal interface IReaderEntryRow
{
    int EntryIndex { get; }
    int FlatIndex { get; }
}

internal sealed record ReaderEntryHeaderRow(
    EntryRecord Entry,
    int ChapterNumber,
    int Position,
    int FlatIndex,
    BookSummary Book,
    bool HasBodyRows,
    ReaderCardContext Context) : IReaderEntryRow
{
    public int EntryIndex => Entry.EntryIndex;
}

internal sealed record ReaderProseSliceRow(
    int EntryIndex,
    int FlatIndex,
    bool IsBhashya,
    string HeaderTitle,
    ProseSlice Slice,
    bool IsFirstInBox,
    bool IsLastInBox,
    bool HasBottomGap,
    ReaderCardContext Context) : IReaderEntryRow;

internal sealed record ReaderSplitSliceRow(
    int EntryIndex,
    int FlatIndex,
    string BhashyaTitle,
    ProseSlice? BhashyaSlice,
    bool IsFirstBhashya,
    bool IsLastBhashya,
    string TeekaTitle,
    ProseSlice? TeekaSlice,
    bool IsFirstTeeka,
    bool IsLastTeeka,
    ReaderCardContext Context) : IReaderEntryRow;

internal sealed record ReaderEntryFooterRow(
    int EntryIndex,
    int FlatIndex,
    ReaderCardContext Context) : IReaderEntryRow;

/// <summary>A divider row that marks the start of a chapter in the continuous list.</summary>
internal sealed record ReaderChapterHeaderRow(
    int ChapterNumber,
    string Title,
    ReaderCardContext Context);

internal sealed record ReaderNavFooterItem(
    BookSummary Book,
    ReaderCardContext Context);

internal sealed record ReaderTocItem(
    TocItem Item,
    int FlatIndex,
    ReaderCardContext Context);

internal sealed class ReaderEntryHeaderCard : Border
{
    private ReaderEntryHeaderRow? _item;
    private ReaderStyleState? _subscribedStyle;

    private readonly StackPanel _cardStack;
    private Border? _adhikaranaBadge;
    private TextBlock? _adhikaranaText;
    private TextBlock? _adhikaranaUpText;
    private TextBlock? _adhikaranaDownText;
    private TextBlock? _headingText;
    private Button? _prevEntryBtn;
    private Button? _nextEntryBtn;
    private Button? _copyBtn;
    private Button? _bmBtn;
    private SelectableDevaChunk? _moolaChunk;
    private Border? _moolaDivider;

    public ReaderEntryHeaderCard()
    {
        _cardStack = new StackPanel { Orientation = Orientation.Vertical };
        Child = _cardStack;

        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => EnsureSubscribed();
        Unloaded += (_, _) => Unsubscribe();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (ReferenceEquals(_item, e.NewValue)) return;
        Unsubscribe();
        _item = e.NewValue as ReaderEntryHeaderRow;
        if (_item is null)
        {
            _cardStack.Children.Clear();
            return;
        }
        BuildForItem(_item);
        if (IsLoaded) EnsureSubscribed();
    }

    private void EnsureSubscribed()
    {
        if (_item is null) return;
        var style = _item.Context.Style;
        if (ReferenceEquals(_subscribedStyle, style)) return;
        Unsubscribe();
        _subscribedStyle = style;
        style.AppearanceChanged += ApplyAppearance;
        style.ActiveEntryChanged += OnActiveEntryChanged;
        ApplyAppearance();
    }

    private void Unsubscribe()
    {
        if (_subscribedStyle is null) return;
        _subscribedStyle.AppearanceChanged -= ApplyAppearance;
        _subscribedStyle.ActiveEntryChanged -= OnActiveEntryChanged;
        _subscribedStyle = null;
    }

    private void OnActiveEntryChanged(int _) => ApplyActiveHighlight();

    private void BuildForItem(ReaderEntryHeaderRow item)
    {
        var entry = item.Entry;
        var book = item.Book;
        var ctx = item.Context;
        var state = ctx.State;
        var style = ctx.Style;
        var pal = style.Palette;

        double topMargin = item.Position == 0 ? 20 : 0;
        double bottomMargin = item.HasBodyRows ? 0 : 16;
        Margin = new Thickness(20, topMargin, 20, bottomMargin);
        CornerRadius = item.HasBodyRows ? new CornerRadius(16, 16, 0, 0) : new CornerRadius(16);
        Padding = item.HasBodyRows ? new Thickness(20, 20, 20, 8) : new Thickness(20);

        _cardStack.Children.Clear();
        _adhikaranaBadge = null;
        _adhikaranaText = null;
        _adhikaranaUpText = null;
        _adhikaranaDownText = null;
        _prevEntryBtn = null;
        _nextEntryBtn = null;
        _moolaChunk = null;
        _moolaDivider = null;

        bool showMoola = style.ShowMoola && !string.IsNullOrEmpty(entry.Moola);

        var hdrDock = new DockPanel
        {
            LastChildFill = false,
            Margin = new Thickness(0, 0, 0, (showMoola || item.HasBodyRows) ? 12 : 0)
        };
        var leftMeta = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        if (!string.IsNullOrEmpty(entry.Adhikarana))
        {
            var adhPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _adhikaranaText = new TextBlock
            {
                Text = entry.Adhikarana,
                FontFamily = UiHelpers.DevaFont,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = pal.Accent,
                VerticalAlignment = VerticalAlignment.Center
            };
            adhPanel.Children.Add(_adhikaranaText);

            if (state.HasPrevAdhikarana(item.FlatIndex))
            {
                _adhikaranaUpText = new TextBlock
                {
                    Text = "↑",
                    FontFamily = UiHelpers.DevaFont,
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    Foreground = pal.Accent,
                    Margin = new Thickness(4, 0, 0, 0)
                };
                var up = UiHelpers.CreatePlainButton(_adhikaranaUpText);
                var pos = item.FlatIndex;
                up.Click += (_, _) => ctx.NavigateInReader(() => state.JumpToPrevAdhikarana(pos));
                adhPanel.Children.Add(up);
            }

            if (state.HasNextAdhikarana(item.FlatIndex))
            {
                _adhikaranaDownText = new TextBlock
                {
                    Text = "↓",
                    FontFamily = UiHelpers.DevaFont,
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    Foreground = pal.Accent,
                    Margin = new Thickness(4, 0, 0, 0)
                };
                var dn = UiHelpers.CreatePlainButton(_adhikaranaDownText);
                var pos = item.FlatIndex;
                dn.Click += (_, _) => ctx.NavigateInReader(() => state.JumpToNextAdhikarana(pos));
                adhPanel.Children.Add(dn);
            }

            _adhikaranaBadge = new Border
            {
                Background = pal.AccentSoft,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 8, 0),
                Child = adhPanel
            };
            leftMeta.Children.Add(_adhikaranaBadge);
        }

        _headingText = new TextBlock
        {
            Text = string.IsNullOrEmpty(entry.Heading) ? entry.EntryId : entry.Heading,
            FontFamily = UiHelpers.DevaFont,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Accent,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 4, 0)
        };
        leftMeta.Children.Add(_headingText);

        if (state.HasPrevEntry(item.FlatIndex))
        {
            _prevEntryBtn = UiHelpers.CreatePillButton("↑", pal, active: true, fontSize: 12, weight: FontWeights.Bold, padding: new Thickness(5, 1, 5, 1), cornerRadius: new CornerRadius(4));
            _prevEntryBtn.Margin = new Thickness(2, 0, 2, 0);
            var pos = item.FlatIndex;
            _prevEntryBtn.Click += (_, _) => ctx.NavigateInReader(() => state.JumpToPrevEntry(pos));
            leftMeta.Children.Add(_prevEntryBtn);
        }

        if (state.HasNextEntry(item.FlatIndex))
        {
            _nextEntryBtn = UiHelpers.CreatePillButton("↓", pal, active: true, fontSize: 12, weight: FontWeights.Bold, padding: new Thickness(5, 1, 5, 1), cornerRadius: new CornerRadius(4));
            _nextEntryBtn.Margin = new Thickness(2, 0, 2, 0);
            var pos = item.FlatIndex;
            _nextEntryBtn.Click += (_, _) => ctx.NavigateInReader(() => state.JumpToNextEntry(pos));
            leftMeta.Children.Add(_nextEntryBtn);
        }

        DockPanel.SetDock(leftMeta, Dock.Left);
        hdrDock.Children.Add(leftMeta);

        var rightActions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _copyBtn = UiHelpers.CreatePillButton(L.T("⧉ प्रतिलिपिः", "⧉ Copy"), pal, active: false, fontSize: 12, weight: FontWeights.SemiBold);
        _copyBtn.Margin = new Thickness(0, 0, 6, 0);
        _copyBtn.ToolTip = L.T("उद्धरणसहितं प्रतिलिपिं करोतु", "Copy with citation");
        _copyBtn.Click += (_, _) =>
        {
            Clipboard.SetText(state.FormatCitationText(entry));
            ctx.ShowToast(L.T($"प्रतिलिखितम् — {book.TitleSa}", $"Copied — {book.TitleSa}"));
        };
        rightActions.Children.Add(_copyBtn);

        bool isBookmarked = state.IsBookmarked(item.ChapterNumber, entry);
        _bmBtn = UiHelpers.CreatePillButton(isBookmarked ? "★" : "☆", pal, active: isBookmarked, fontSize: 14, weight: FontWeights.Bold);
        _bmBtn.Click += (_, _) =>
        {
            bool added = state.ToggleBookmark(item.ChapterNumber, entry);
            ctx.ShowToast(added ? L.T("चिह्नितम्", "Bookmarked") : L.T("चिह्नं निष्कासितम्", "Bookmark removed"));
            if (_bmBtn is not null)
            {
                UiHelpers.UpdatePillButton(_bmBtn, added ? "★" : "☆", ctx.Style.Palette, active: added);
            }
        };
        rightActions.Children.Add(_bmBtn);

        DockPanel.SetDock(rightActions, Dock.Right);
        hdrDock.Children.Add(rightActions);
        _cardStack.Children.Add(hdrDock);

        if (showMoola)
        {
            _moolaChunk = new SelectableDevaChunk(
                entry.Moola,
                style.FontSize * 1.15,
                style.LineSpacing,
                FontWeights.SemiBold,
                pal.Text)
            {
                Margin = new Thickness(0, 0, 0, item.HasBodyRows ? 10 : 0)
            };
            _cardStack.Children.Add(_moolaChunk);

            if (item.HasBodyRows)
            {
                _moolaDivider = new Border
                {
                    Height = 1,
                    Background = pal.Border,
                    Margin = new Thickness(0, 0, 0, 4)
                };
                _cardStack.Children.Add(_moolaDivider);
            }
        }

        ApplyAppearance();
    }

    private void ApplyActiveHighlight()
    {
        if (_item is null) return;
        var style = _item.Context.Style;
        var pal = style.Palette;
        bool isActive = _item.FlatIndex == style.ActiveEntryIndex;
        double b = isActive ? 2 : 1;
        BorderBrush = isActive ? pal.Accent : pal.Border;
        BorderThickness = _item.HasBodyRows ? new Thickness(b, b, b, 0) : new Thickness(b);
    }

    private void ApplyAppearance()
    {
        if (_item is null) return;
        var style = _item.Context.Style;
        var pal = style.Palette;

        Background = pal.Card;
        ApplyActiveHighlight();

        if (_adhikaranaBadge is not null) _adhikaranaBadge.Background = pal.AccentSoft;
        if (_adhikaranaText is not null) _adhikaranaText.Foreground = pal.Accent;
        if (_adhikaranaUpText is not null) _adhikaranaUpText.Foreground = pal.Accent;
        if (_adhikaranaDownText is not null) _adhikaranaDownText.Foreground = pal.Accent;
        if (_headingText is not null) _headingText.Foreground = pal.Accent;
        if (_prevEntryBtn is not null) UiHelpers.UpdatePillButton(_prevEntryBtn, null, pal, active: true);
        if (_nextEntryBtn is not null) UiHelpers.UpdatePillButton(_nextEntryBtn, null, pal, active: true);
        if (_copyBtn is not null) UiHelpers.UpdatePillButton(_copyBtn, null, pal, active: false);
        if (_bmBtn is not null)
        {
            bool isBookmarked = _item.Context.State.IsBookmarked(_item.ChapterNumber, _item.Entry);
            UiHelpers.UpdatePillButton(_bmBtn, isBookmarked ? "★" : "☆", pal, active: isBookmarked);
        }
        if (_moolaDivider is not null) _moolaDivider.Background = pal.Border;
        _moolaChunk?.UpdateStyle(style.FontSize * 1.15, style.LineSpacing, pal.Text);
    }
}

internal static class SliceBoxHelper
{
    public static Border BuildSliceBox(
        bool isBhashya,
        string headerTitle,
        ProseSlice slice,
        bool isFirst,
        bool isLast,
        ReaderStyleState style,
        out TextBlock? headerOut,
        List<SelectableDevaChunk> chunkTargets)
    {
        var pal = style.Palette;
        var stack = new StackPanel { Orientation = Orientation.Vertical };
        headerOut = null;

        if (isFirst)
        {
            headerOut = new TextBlock
            {
                Text = $"॥ {headerTitle} ॥",
                FontFamily = UiHelpers.DevaFont,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = pal.Accent,
                Margin = new Thickness(0, 0, 0, 6)
            };
            stack.Children.Add(headerOut);
        }

        for (int i = 0; i < slice.Paragraphs.Count; i++)
        {
            var chunk = new SelectableDevaChunk(
                slice.Paragraphs[i],
                style.FontSize,
                style.LineSpacing,
                FontWeights.Normal,
                pal.Text)
            {
                Margin = new Thickness(0, 0, 0, (!isLast || i + 1 < slice.Paragraphs.Count) ? style.LineSpacing + 6 : 0)
            };
            chunkTargets.Add(chunk);
            stack.Children.Add(chunk);
        }

        var radius = (isFirst, isLast) switch
        {
            (true, true) => new CornerRadius(12),
            (true, false) => new CornerRadius(12, 12, 0, 0),
            (false, true) => new CornerRadius(0, 0, 12, 12),
            _ => new CornerRadius(0)
        };
        var thickness = new Thickness(1, isFirst ? 1 : 0, 1, isLast ? 1 : 0);
        var padding = new Thickness(14, isFirst ? 14 : 0, 14, isLast ? 14 : 0);

        return new Border
        {
            Background = isBhashya ? pal.BhashyaBg : pal.Bg,
            BorderBrush = isBhashya ? pal.AccentBorderSoft : pal.Border,
            BorderThickness = thickness,
            CornerRadius = radius,
            Padding = padding,
            Child = stack
        };
    }

    public static void UpdateSliceAppearance(
        Border box,
        bool isBhashya,
        bool isLast,
        TextBlock? header,
        List<SelectableDevaChunk> chunks,
        ReaderStyleState style)
    {
        var pal = style.Palette;
        box.Background = isBhashya ? pal.BhashyaBg : pal.Bg;
        box.BorderBrush = isBhashya ? pal.AccentBorderSoft : pal.Border;
        if (header is not null) header.Foreground = pal.Accent;
        for (int i = 0; i < chunks.Count; i++)
        {
            chunks[i].UpdateStyle(style.FontSize, style.LineSpacing, pal.Text);
            chunks[i].Margin = new Thickness(0, 0, 0, (!isLast || i + 1 < chunks.Count) ? style.LineSpacing + 6 : 0);
        }
    }
}

internal sealed class ReaderProseSliceCard : Border
{
    private ReaderProseSliceRow? _item;
    private ReaderStyleState? _subscribedStyle;
    private Border? _innerBox;
    private TextBlock? _header;
    private readonly List<SelectableDevaChunk> _chunks = [];

    public ReaderProseSliceCard()
    {
        Margin = new Thickness(20, 0, 20, 0);
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => EnsureSubscribed();
        Unloaded += (_, _) => Unsubscribe();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (ReferenceEquals(_item, e.NewValue)) return;
        Unsubscribe();
        _item = e.NewValue as ReaderProseSliceRow;
        if (_item is null)
        {
            Child = null;
            return;
        }
        BuildForItem(_item);
        if (IsLoaded) EnsureSubscribed();
    }

    private void EnsureSubscribed()
    {
        if (_item is null) return;
        var style = _item.Context.Style;
        if (ReferenceEquals(_subscribedStyle, style)) return;
        Unsubscribe();
        _subscribedStyle = style;
        style.AppearanceChanged += ApplyAppearance;
        style.ActiveEntryChanged += OnActiveEntryChanged;
        ApplyAppearance();
    }

    private void Unsubscribe()
    {
        if (_subscribedStyle is null) return;
        _subscribedStyle.AppearanceChanged -= ApplyAppearance;
        _subscribedStyle.ActiveEntryChanged -= OnActiveEntryChanged;
        _subscribedStyle = null;
    }

    private void OnActiveEntryChanged(int _) => ApplyActiveHighlight();

    private void BuildForItem(ReaderProseSliceRow item)
    {
        _chunks.Clear();
        Padding = new Thickness(20, 0, 20, item.HasBottomGap ? 12 : 0);
        _innerBox = SliceBoxHelper.BuildSliceBox(
            item.IsBhashya,
            item.HeaderTitle,
            item.Slice,
            item.IsFirstInBox,
            item.IsLastInBox,
            item.Context.Style,
            out _header,
            _chunks);
        Child = _innerBox;
        ApplyAppearance();
    }

    private void ApplyActiveHighlight()
    {
        if (_item is null) return;
        var style = _item.Context.Style;
        var pal = style.Palette;
        bool isActive = _item.FlatIndex == style.ActiveEntryIndex;
        double b = isActive ? 2 : 1;
        BorderBrush = isActive ? pal.Accent : pal.Border;
        BorderThickness = new Thickness(b, 0, b, 0);
    }

    private void ApplyAppearance()
    {
        if (_item is null || _innerBox is null) return;
        var style = _item.Context.Style;
        Background = style.Palette.Card;
        ApplyActiveHighlight();
        SliceBoxHelper.UpdateSliceAppearance(_innerBox, _item.IsBhashya, _item.IsLastInBox, _header, _chunks, style);
    }
}

internal sealed class ReaderSplitSliceCard : Border
{
    private ReaderSplitSliceRow? _item;
    private ReaderStyleState? _subscribedStyle;

    private readonly Grid _grid;
    private Border? _bhBox;
    private TextBlock? _bhHeader;
    private readonly List<SelectableDevaChunk> _bhChunks = [];

    private Border? _tkBox;
    private TextBlock? _tkHeader;
    private readonly List<SelectableDevaChunk> _tkChunks = [];

    public ReaderSplitSliceCard()
    {
        Margin = new Thickness(20, 0, 20, 0);
        Padding = new Thickness(20, 0, 20, 0);

        _grid = new Grid();
        _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
        _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Child = _grid;

        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => EnsureSubscribed();
        Unloaded += (_, _) => Unsubscribe();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (ReferenceEquals(_item, e.NewValue)) return;
        Unsubscribe();
        _item = e.NewValue as ReaderSplitSliceRow;
        if (_item is null)
        {
            _grid.Children.Clear();
            return;
        }
        BuildForItem(_item);
        if (IsLoaded) EnsureSubscribed();
    }

    private void EnsureSubscribed()
    {
        if (_item is null) return;
        var style = _item.Context.Style;
        if (ReferenceEquals(_subscribedStyle, style)) return;
        Unsubscribe();
        _subscribedStyle = style;
        style.AppearanceChanged += ApplyAppearance;
        style.ActiveEntryChanged += OnActiveEntryChanged;
        ApplyAppearance();
    }

    private void Unsubscribe()
    {
        if (_subscribedStyle is null) return;
        _subscribedStyle.AppearanceChanged -= ApplyAppearance;
        _subscribedStyle.ActiveEntryChanged -= OnActiveEntryChanged;
        _subscribedStyle = null;
    }

    private void OnActiveEntryChanged(int _) => ApplyActiveHighlight();

    private void BuildForItem(ReaderSplitSliceRow item)
    {
        _grid.Children.Clear();
        _bhChunks.Clear();
        _tkChunks.Clear();
        _bhBox = null;
        _bhHeader = null;
        _tkBox = null;
        _tkHeader = null;

        var style = item.Context.Style;
        if (item.BhashyaSlice is not null)
        {
            _bhBox = SliceBoxHelper.BuildSliceBox(
                isBhashya: true,
                item.BhashyaTitle,
                item.BhashyaSlice,
                item.IsFirstBhashya,
                item.IsLastBhashya,
                style,
                out _bhHeader,
                _bhChunks);
            _bhBox.VerticalAlignment = item.IsLastBhashya ? VerticalAlignment.Top : VerticalAlignment.Stretch;
            Grid.SetColumn(_bhBox, 0);
            _grid.Children.Add(_bhBox);
        }

        if (item.TeekaSlice is not null)
        {
            _tkBox = SliceBoxHelper.BuildSliceBox(
                isBhashya: false,
                item.TeekaTitle,
                item.TeekaSlice,
                item.IsFirstTeeka,
                item.IsLastTeeka,
                style,
                out _tkHeader,
                _tkChunks);
            _tkBox.VerticalAlignment = item.IsLastTeeka ? VerticalAlignment.Top : VerticalAlignment.Stretch;
            Grid.SetColumn(_tkBox, 2);
            _grid.Children.Add(_tkBox);
        }

        ApplyAppearance();
    }

    private void ApplyActiveHighlight()
    {
        if (_item is null) return;
        var style = _item.Context.Style;
        var pal = style.Palette;
        bool isActive = _item.FlatIndex == style.ActiveEntryIndex;
        double b = isActive ? 2 : 1;
        BorderBrush = isActive ? pal.Accent : pal.Border;
        BorderThickness = new Thickness(b, 0, b, 0);
    }

    private void ApplyAppearance()
    {
        if (_item is null) return;
        var style = _item.Context.Style;
        Background = style.Palette.Card;
        ApplyActiveHighlight();

        if (_bhBox is not null)
        {
            SliceBoxHelper.UpdateSliceAppearance(_bhBox, isBhashya: true, _item.IsLastBhashya, _bhHeader, _bhChunks, style);
        }
        if (_tkBox is not null)
        {
            SliceBoxHelper.UpdateSliceAppearance(_tkBox, isBhashya: false, _item.IsLastTeeka, _tkHeader, _tkChunks, style);
        }
    }
}

internal sealed class ReaderEntryFooterCard : Border
{
    private ReaderEntryFooterRow? _item;
    private ReaderStyleState? _subscribedStyle;

    public ReaderEntryFooterCard()
    {
        Height = 20;
        CornerRadius = new CornerRadius(0, 0, 16, 16);
        Margin = new Thickness(20, 0, 20, 16);

        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => EnsureSubscribed();
        Unloaded += (_, _) => Unsubscribe();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (ReferenceEquals(_item, e.NewValue)) return;
        Unsubscribe();
        _item = e.NewValue as ReaderEntryFooterRow;
        if (_item is null) return;
        ApplyAppearance();
        if (IsLoaded) EnsureSubscribed();
    }

    private void EnsureSubscribed()
    {
        if (_item is null) return;
        var style = _item.Context.Style;
        if (ReferenceEquals(_subscribedStyle, style)) return;
        Unsubscribe();
        _subscribedStyle = style;
        style.AppearanceChanged += ApplyAppearance;
        style.ActiveEntryChanged += OnActiveEntryChanged;
        ApplyAppearance();
    }

    private void Unsubscribe()
    {
        if (_subscribedStyle is null) return;
        _subscribedStyle.AppearanceChanged -= ApplyAppearance;
        _subscribedStyle.ActiveEntryChanged -= OnActiveEntryChanged;
        _subscribedStyle = null;
    }

    private void OnActiveEntryChanged(int _) => ApplyAppearance();

    private void ApplyAppearance()
    {
        if (_item is null) return;
        var style = _item.Context.Style;
        var pal = style.Palette;
        bool isActive = _item.FlatIndex == style.ActiveEntryIndex;
        double b = isActive ? 2 : 1;
        Background = pal.Card;
        BorderBrush = isActive ? pal.Accent : pal.Border;
        BorderThickness = new Thickness(b, 0, b, b);
    }
}

internal sealed class ReaderNavFooterCard : DockPanel
{
    private ReaderNavFooterItem? _item;
    private ReaderStyleState? _subscribedStyle;
    private Button? _prevBtn;
    private Button? _nextBtn;

    public ReaderNavFooterCard()
    {
        LastChildFill = false;
        Margin = new Thickness(20, 8, 20, 20);

        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => EnsureSubscribed();
        Unloaded += (_, _) => Unsubscribe();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (ReferenceEquals(_item, e.NewValue)) return;
        Unsubscribe();
        _item = e.NewValue as ReaderNavFooterItem;
        if (_item is null)
        {
            Children.Clear();
            return;
        }
        BuildForItem(_item);
        if (IsLoaded) EnsureSubscribed();
    }

    private void EnsureSubscribed()
    {
        if (_item is null) return;
        var style = _item.Context.Style;
        if (ReferenceEquals(_subscribedStyle, style)) return;
        Unsubscribe();
        _subscribedStyle = style;
        style.AppearanceChanged += ApplyPalette;
        ApplyPalette();
    }

    private void Unsubscribe()
    {
        if (_subscribedStyle is null) return;
        _subscribedStyle.AppearanceChanged -= ApplyPalette;
        _subscribedStyle = null;
    }

    private void BuildForItem(ReaderNavFooterItem item)
    {
        Children.Clear();
        _prevBtn = null;
        _nextBtn = null;

        var ctx = item.Context;
        var state = ctx.State;
        var pal = ctx.Style.Palette;
        var book = item.Book;

        if (state.HasPrevSection())
        {
            var label = state.Padas.Count > 1
                ? (book.Id == "brahmasutra" ? L.T("← पूर्वः पादः", "← Previous pada") : L.T("← पूर्वः विभागः", "← Previous section"))
                : L.T("← पूर्वः", "← Previous");
            _prevBtn = UiHelpers.CreatePillButton(label, pal, active: false, fontSize: 13, weight: FontWeights.Bold);
            _prevBtn.Click += (_, _) => ctx.JumpPrevSection();
            SetDock(_prevBtn, Dock.Left);
            Children.Add(_prevBtn);
        }

        if (state.HasNextSection())
        {
            var label = state.Padas.Count > 1
                ? (book.Id == "brahmasutra" ? L.T("अग्रिमः पादः →", "Next pada →") : L.T("अग्रिमः विभागः →", "Next section →"))
                : L.T("अग्रिमः →", "Next →");
            _nextBtn = UiHelpers.CreatePillButton(label, pal, active: true, solid: true, fontSize: 13, weight: FontWeights.Bold);
            _nextBtn.Click += (_, _) => ctx.JumpNextSection();
            SetDock(_nextBtn, Dock.Right);
            Children.Add(_nextBtn);
        }
    }

    private void ApplyPalette()
    {
        if (_item is null) return;
        var pal = _item.Context.Style.Palette;
        if (_prevBtn is not null) UiHelpers.UpdatePillButton(_prevBtn, null, pal, active: false);
        if (_nextBtn is not null) UiHelpers.UpdatePillButton(_nextBtn, null, pal, active: true, solid: true);
    }
}

internal sealed class ReaderChapterHeaderCard : Border
{
    private ReaderChapterHeaderRow? _item;
    private ReaderStyleState? _subscribedStyle;
    private TextBlock? _titleText;
    private TextBlock? _labelText;

    public ReaderChapterHeaderCard()
    {
        CornerRadius = new CornerRadius(14);
        BorderThickness = new Thickness(1);
        Padding = new Thickness(18, 14, 18, 14);
        Margin = new Thickness(20, 26, 20, 10);

        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => EnsureSubscribed();
        Unloaded += (_, _) => Unsubscribe();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (ReferenceEquals(_item, e.NewValue)) return;
        Unsubscribe();
        _item = e.NewValue as ReaderChapterHeaderRow;
        if (_item is null)
        {
            Child = null;
            return;
        }
        BuildForItem(_item);
        if (IsLoaded) EnsureSubscribed();
    }

    private void EnsureSubscribed()
    {
        if (_item is null) return;
        var style = _item.Context.Style;
        if (ReferenceEquals(_subscribedStyle, style)) return;
        Unsubscribe();
        _subscribedStyle = style;
        style.AppearanceChanged += ApplyAppearance;
        ApplyAppearance();
    }

    private void Unsubscribe()
    {
        if (_subscribedStyle is null) return;
        _subscribedStyle.AppearanceChanged -= ApplyAppearance;
        _subscribedStyle = null;
    }

    private void BuildForItem(ReaderChapterHeaderRow item)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical };

        _labelText = new TextBlock
        {
            Text = $"{L.T("अध्यायः", "Chapter")} {L.Num(item.ChapterNumber)}",
            FontFamily = UiHelpers.DevaFont,
            FontSize = 11.5,
            FontWeight = FontWeights.SemiBold
        };
        stack.Children.Add(_labelText);

        if (!string.IsNullOrEmpty(item.Title))
        {
            _titleText = new TextBlock
            {
                Text = item.Title,
                FontFamily = UiHelpers.DevaFont,
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 3, 0, 0)
            };
            stack.Children.Add(_titleText);
        }

        Child = stack;
        ApplyAppearance();
    }

    private void ApplyAppearance()
    {
        if (_item is null) return;
        var pal = _item.Context.Style.Palette;
        Background = pal.AccentSoft;
        BorderBrush = pal.Accent;
        if (_labelText is not null) _labelText.Foreground = pal.Muted;
        if (_titleText is not null) _titleText.Foreground = pal.Accent;
    }
}

internal sealed class ReaderItemTemplateSelector : DataTemplateSelector
{
    private static readonly DataTemplate ChapterTemplate = CreateTemplate(typeof(ReaderChapterHeaderCard));
    private static readonly DataTemplate HeaderTemplate = CreateTemplate(typeof(ReaderEntryHeaderCard));
    private static readonly DataTemplate ProseTemplate = CreateTemplate(typeof(ReaderProseSliceCard));
    private static readonly DataTemplate SplitTemplate = CreateTemplate(typeof(ReaderSplitSliceCard));
    private static readonly DataTemplate EntryFooterTemplate = CreateTemplate(typeof(ReaderEntryFooterCard));
    private static readonly DataTemplate NavFooterTemplate = CreateTemplate(typeof(ReaderNavFooterCard));

    private static DataTemplate CreateTemplate(Type elementType)
    {
        var template = new DataTemplate { VisualTree = new FrameworkElementFactory(elementType) };
        return template;
    }

    public override DataTemplate SelectTemplate(object item, DependencyObject container) => item switch
    {
        ReaderChapterHeaderRow => ChapterTemplate,
        ReaderEntryHeaderRow => HeaderTemplate,
        ReaderProseSliceRow => ProseTemplate,
        ReaderSplitSliceRow => SplitTemplate,
        ReaderEntryFooterRow => EntryFooterTemplate,
        _ => NavFooterTemplate
    };
}

internal sealed class ReaderTocCard : Border
{
    private ReaderTocItem? _tocItem;
    private ReaderStyleState? _subscribedStyle;

    private readonly StackPanel _stack;
    private TextBlock? _adhikaranaText;
    private TextBlock? _headingText;
    private TextBlock? _previewText;
    private readonly Button _btn;

    public ReaderTocCard()
    {
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(8);
        Padding = new Thickness(9);
        Margin = new Thickness(0, 0, 10, 6);

        _stack = new StackPanel { Orientation = Orientation.Vertical };
        _btn = UiHelpers.CreatePlainButton(_stack);
        _btn.Click += (_, _) =>
        {
            if (_tocItem is null) return;
            var flat = _tocItem.FlatIndex;
            _tocItem.Context.NavigateInReader(() => _tocItem.Context.State.SelectFlatEntry(flat));
        };
        Child = _btn;

        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => EnsureSubscribed();
        Unloaded += (_, _) => Unsubscribe();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (ReferenceEquals(_tocItem, e.NewValue)) return;
        Unsubscribe();
        _tocItem = e.NewValue as ReaderTocItem;
        if (_tocItem is null)
        {
            _stack.Children.Clear();
            return;
        }

        BuildForItem(_tocItem);
        if (IsLoaded) EnsureSubscribed();
    }

    private void EnsureSubscribed()
    {
        if (_tocItem is null) return;
        var style = _tocItem.Context.Style;
        if (ReferenceEquals(_subscribedStyle, style)) return;
        Unsubscribe();
        _subscribedStyle = style;
        style.AppearanceChanged += ApplyAppearance;
        style.ActiveEntryChanged += OnActiveEntryChanged;
        ApplyAppearance();
    }

    private void Unsubscribe()
    {
        if (_subscribedStyle is null) return;
        _subscribedStyle.AppearanceChanged -= ApplyAppearance;
        _subscribedStyle.ActiveEntryChanged -= OnActiveEntryChanged;
        _subscribedStyle = null;
    }

    private void OnActiveEntryChanged(int _) => ApplyActiveHighlight();

    private void BuildForItem(ReaderTocItem tocItem)
    {
        _stack.Children.Clear();
        _adhikaranaText = null;
        _headingText = null;
        _previewText = null;

        var item = tocItem.Item;
        var pal = tocItem.Context.Style.Palette;

        if (!string.IsNullOrEmpty(item.Adhikarana))
        {
            _adhikaranaText = new TextBlock
            {
                Text = item.Adhikarana,
                FontFamily = UiHelpers.DevaFont,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = pal.Accent,
                TextWrapping = TextWrapping.Wrap
            };
            _stack.Children.Add(_adhikaranaText);
        }

        _headingText = new TextBlock
        {
            Text = string.IsNullOrEmpty(item.Heading) ? item.EntryId : item.Heading,
            FontFamily = UiHelpers.DevaFont,
            FontSize = 13.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = pal.Text,
            TextWrapping = TextWrapping.Wrap
        };
        _stack.Children.Add(_headingText);

        if (!string.IsNullOrEmpty(item.MoolaPreview))
        {
            _previewText = new TextBlock
            {
                Text = item.MoolaPreview,
                FontFamily = UiHelpers.DevaFont,
                FontSize = 12,
                Foreground = pal.Muted,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _stack.Children.Add(_previewText);
        }

        ApplyAppearance();
    }

    private void ApplyActiveHighlight()
    {
        if (_tocItem is null) return;
        var style = _tocItem.Context.Style;
        var pal = style.Palette;
        bool active = _tocItem.FlatIndex == style.ActiveEntryIndex;
        Background = active ? pal.AccentSoft : pal.Bg;
        BorderBrush = active ? pal.Accent : pal.Border;
    }

    private void ApplyAppearance()
    {
        if (_tocItem is null) return;
        var pal = _tocItem.Context.Style.Palette;
        ApplyActiveHighlight();
        if (_adhikaranaText is not null) _adhikaranaText.Foreground = pal.Accent;
        if (_headingText is not null) _headingText.Foreground = pal.Text;
        if (_previewText is not null) _previewText.Foreground = pal.Muted;
    }
}
