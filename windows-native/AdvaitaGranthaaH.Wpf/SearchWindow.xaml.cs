using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using AdvaitaGranthaaH.Core;

namespace AdvaitaGranthaaH.Wpf;

/// <summary>
/// The search sheet. Unlike a dialog it opens modeless, so picking a result
/// reads in the page at once and comes back to the same answer; it can be
/// minimized to a small chip (see <see cref="MinimizedSearchChip"/>), so the
/// page can be read without losing the answer. One window per reader, kept
/// alive while the state says the search is open.
/// </summary>
public partial class SearchWindow : Window
{
    private readonly AppState _state;
    private readonly WpfPalette _pal;
    private readonly Action<SearchHit> _onPick;
    private readonly DispatcherTimer _searchTimer;
    private bool _closed;

    public SearchWindow(AppState state, WpfPalette pal, Action<SearchHit> onPick)
    {
        InitializeComponent();
        _state = state;
        _pal = pal;
        _onPick = onPick;

        Title = L.T("अन्वेषणम् — अद्वैतग्रन्थाः", "Search — Advaita GranthaaH");
        PlaceholderText.Text = L.T("अन्वेषणम् — पदं वा वाक्यं लिखतु...", "Search — type a word or phrase…");
        CurrentBookCheck.Content = L.T("अस्मिन् ग्रन्थे", "This text only");
        MinimizeBtnText.Text = "—";
        MinimizeBtn.ToolTip = L.T("संकोचय", "Minimize");
        CloseBtnText.Text = L.T("पिदधातु", "Close");
        HintText.Text = L.T("गन्तुं परिणामं स्पृशतु", "Select a result to open it");

        ApplyPalette();

        CurrentBookCheck.Visibility = _state.ActiveBook is not null ? Visibility.Visible : Visibility.Collapsed;
        CurrentBookCheck.IsChecked = _state.SearchCurrentBookOnly;
        QueryBox.Text = _state.SearchQuery;
        PlaceholderText.Visibility = string.IsNullOrEmpty(QueryBox.Text) ? Visibility.Visible : Visibility.Collapsed;

        RenderResults();

        _state.PropertyChanged += OnStateChanged;

        // The search runs a moment after the last keystroke, so typing never
        // waits for the corpus.
        _searchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        _searchTimer.Tick += (_, _) =>
        {
            _searchTimer.Stop();
            _state.RunSearch();
        };

        Loaded += (_, _) =>
        {
            QueryBox.Focus();
            QueryBox.CaretIndex = QueryBox.Text.Length;
        };
        Activated += (_, _) =>
        {
            QueryBox.Focus();
        };

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                CloseSearch();
                e.Handled = true;
            }
        };

        Closed += (_, _) =>
        {
            _state.PropertyChanged -= OnStateChanged;
            _searchTimer.Stop();
        };
    }

    private void OnStateChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (!_state.SearchOpen || !_state.SearchMinimized)
        {
            RenderResults();
        }
    }

    private void ApplyPalette()
    {
        WpfPalette.ApplyScrollBrushes(_pal);
        Background = _pal.Card;
        Foreground = _pal.Text;

        QueryBorder.Background = _pal.Bg;
        QueryBorder.BorderBrush = _pal.Border;
        QueryBox.Foreground = _pal.Text;
        QueryBox.CaretBrush = _pal.Accent;
        PlaceholderText.Foreground = _pal.Muted;

        CurrentBookCheck.Foreground = _pal.Text;

        MinimizeBtnBorder.Background = _pal.Bg;
        MinimizeBtnBorder.BorderBrush = _pal.Border;
        MinimizeBtnText.Foreground = _pal.Text;

        CloseBtnBorder.Background = _pal.Bg;
        CloseBtnBorder.BorderBrush = _pal.Border;
        CloseBtnText.Foreground = _pal.Text;

        StatsText.Foreground = _pal.Muted;
        HintText.Foreground = _pal.Muted;
        DividerBorder.Background = _pal.Border;
    }

    private void QueryBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        PlaceholderText.Visibility = string.IsNullOrEmpty(QueryBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        _state.SearchQuery = QueryBox.Text;
        _searchTimer.Stop();
        _searchTimer.Start();
    }

    private void CurrentBookCheck_Changed(object sender, RoutedEventArgs e)
    {
        _state.SearchCurrentBookOnly = CurrentBookCheck.IsChecked == true;
        _state.RunSearch();
    }

    private void MinimizeBtn_Click(object sender, RoutedEventArgs e)
    {
        _state.SearchMinimized = true;
        Hide();
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => CloseSearch();

    private void CloseSearch()
    {
        if (_closed) return;
        _closed = true;
        _state.CloseSearch();
        Close();
    }

    private void RenderResults()
    {
        var countDeva = L.Num(_state.SearchHits.Count);
        var versesDeva = L.Num(_state.SearchVerseCount);
        var msDeva = L.Num(_state.SearchElapsedMs.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
        StatsText.Text = _state.SearchQuery.Trim().Length >= 2
            ? L.T($"{countDeva} उद्धरणानि · {versesDeva} मन्त्रेषु ({msDeva} मिलिसेकण्ड्)",
                  $"{countDeva} matches · {versesDeva} verses ({msDeva} ms)")
            : "";

        var query = _state.SearchQuery.Trim();
        ResultsPanel.Children.Clear();
        foreach (var hit in _state.SearchHits)
        {
            var stack = new StackPanel { Orientation = Orientation.Vertical };

            var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var title = new TextBlock
            {
                Text = $"{hit.BookTitleSa} • {(string.IsNullOrEmpty(hit.Heading) ? hit.EntryId : hit.Heading)}",
                FontFamily = UiHelpers.DevaFont,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = _pal.Accent,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(title, 0);

            var layer = new TextBlock
            {
                Text = string.IsNullOrEmpty(hit.LayerSa) ? "" : $"॥ {hit.LayerSa} ॥",
                FontFamily = UiHelpers.DevaFont,
                FontSize = 11.5,
                Foreground = _pal.Accent,
                Margin = new Thickness(8, 0, 0, 0)
            };
            Grid.SetColumn(layer, 1);

            var div = new TextBlock
            {
                Text = SanskritFormat.FormatDivisionItem(hit.BookId, hit.Collection, hit.ChapterNumber, L.IsEnglish),
                FontFamily = UiHelpers.DevaFont,
                FontSize = 12,
                Foreground = _pal.Muted,
                Margin = new Thickness(8, 0, 0, 0)
            };
            Grid.SetColumn(div, 2);

            headerGrid.Children.Add(title);
            headerGrid.Children.Add(layer);
            headerGrid.Children.Add(div);

            stack.Children.Add(headerGrid);
            stack.Children.Add(UiHelpers.CreateHighlightedSnippet(hit.SnippetText, _pal, 14, query));

            var card = new Border
            {
                Background = _pal.Bg,
                BorderBrush = _pal.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 8),
                Child = stack
            };

            var btn = UiHelpers.CreatePlainButton(card);
            var captured = hit;
            btn.Click += (_, _) => _onPick(captured);

            ResultsPanel.Children.Add(btn);
        }
    }
}

/// <summary>
/// The minimized search: a small floating bar in the reader's own bar, so
/// the answer is never lost when the sheet is put away, and one click or
/// drag brings it back. The ✕ drops the answer instead. Dragging it moves
/// the bar; a click without a drag is its bring-back.
/// </summary>
internal sealed class MinimizedSearchChip : Border
{
    private readonly AppState _state;
    private readonly WpfPalette _pal;
    private readonly Action _onOpen;
    private Point? _dragFrom;
    private Point _start;

    public MinimizedSearchChip(AppState state, WpfPalette pal, Action onOpen, Point start)
    {
        _state = state;
        _pal = pal;
        _onOpen = onOpen;
        _start = start;

        Background = pal.Card;
        BorderBrush = pal.Accent;
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(8);
        Padding = new Thickness(10, 6, 10, 6);
        Cursor = Cursors.Hand;
        ToolTip = L.T("अन्वेषणं पुनः उद्घाटय", "Open the search again");

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(new TextBlock
        {
            Text = "🔍",
            FontFamily = UiHelpers.DevaFont,
            FontSize = 11,
            Foreground = pal.Accent,
            Margin = new Thickness(0, 0, 6, 0)
        });
        row.Children.Add(new TextBlock
        {
            Text = _state.SearchHits.Count == 0
                ? L.T("अन्वेषणम्", "Search")
                : $"{L.Num(_state.SearchHits.Count)} · {_state.SearchQuery.Trim()}",
            FontFamily = UiHelpers.DevaFont,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = pal.Text,
            MaxWidth = 240,
            TextTrimming = TextTrimming.CharacterEllipsis
        });

        var close = UiHelpers.CreatePlainButton(new TextBlock
        {
            Text = "✕",
            FontFamily = UiHelpers.DevaFont,
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Muted,
            Margin = new Thickness(6, 0, 0, 0)
        });
        close.ToolTip = L.T("अन्वेषणं पिदधातु", "Close the search");
        close.Click += (_, _) => _state.CloseSearch();
        row.Children.Add(close);

        Child = row;

        MouseLeftButtonDown += (_, e) =>
        {
            _dragFrom = e.GetPosition(this);
            _start = new Point(Canvas.GetLeft(this), Canvas.GetTop(this));
            CaptureMouse();
            e.Handled = true;
        };
        MouseMove += (_, e) =>
        {
            if (_dragFrom is null) return;
            var at = e.GetPosition(Parent as UIElement);
            double left = Math.Max(0, _start.X + at.X - _dragFrom.Value.X);
            double top = Math.Max(0, _start.Y + at.Y - _dragFrom.Value.Y);
            Canvas.SetLeft(this, left);
            Canvas.SetTop(this, top);
        };
        MouseLeftButtonUp += (_, e) =>
        {
            bool wasDrag = _dragFrom is not null &&
                (Math.Abs(Canvas.GetLeft(this) - _start.X) > 4 || Math.Abs(Canvas.GetTop(this) - _start.Y) > 4);
            _dragFrom = null;
            ReleaseMouseCapture();
            if (!wasDrag) _onOpen();
            e.Handled = true;
        };
    }

    public Point Position => new(Canvas.GetLeft(this), Canvas.GetTop(this));
}
