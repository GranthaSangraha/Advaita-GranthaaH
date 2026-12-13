using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using AdvaitaGranthaaH.Core;

namespace AdvaitaGranthaaH.Wpf;

internal static class UiHelpers
{
    private static readonly FontFamily FallbackDevaFont = new("Nirmala UI, Sanskrit Text, Mangal, Segoe UI");

    /// <summary>The bundled Noto Serif Devanagari, four weights, from the
    /// assembly's own resources — no install needed on the machine.</summary>
    private static readonly FontFamily BundledSerifFont =
        new(new Uri("pack://application:,,,/"), "./Fonts/#Noto Serif Devanagari");

    /// <summary>The page's face: the bundled serif unless the reader chose the
    /// device's own Devanagari. The chrome is set in whichever is chosen, as it
    /// always was on Windows.</summary>
    public static FontFamily DevaFamily { get; set; } = BundledSerifFont;

    public static FontFamily DevaFont => DevaFamily;

    private static readonly ControlTemplate FlatButtonTemplate = CreateFlatButtonTemplate();

    private static ControlTemplate CreateFlatButtonTemplate()
    {
        var template = new ControlTemplate(typeof(Button));
        template.VisualTree = new FrameworkElementFactory(typeof(ContentPresenter));
        return template;
    }

    public static Button CreatePillButton(
        string text,
        WpfPalette pal,
        bool active,
        bool solid = false,
        double fontSize = 13,
        FontWeight? weight = null,
        Thickness? padding = null,
        CornerRadius? cornerRadius = null)
    {
        var bg = solid ? pal.AccentFill : (active ? pal.AccentSoft : pal.Bg);
        var fg = solid ? Brushes.White : (active ? pal.Accent : pal.Text);
        var borderBrush = (solid || active) ? pal.Accent : pal.Border;

        var tb = new TextBlock
        {
            Text = text,
            FontFamily = DevaFont,
            FontSize = fontSize,
            FontWeight = weight ?? FontWeights.SemiBold,
            Foreground = fg,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var border = new Border
        {
            Background = bg,
            BorderBrush = borderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = cornerRadius ?? new CornerRadius(8),
            Padding = padding ?? new Thickness(11, 6, 11, 6),
            Child = tb
        };

        var btn = new Button
        {
            Content = border,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            Cursor = Cursors.Hand,
            Focusable = false
        };

        btn.Template = FlatButtonTemplate;

        return btn;
    }

    public static void UpdatePillButton(
        Button btn,
        string? text,
        WpfPalette pal,
        bool active,
        bool solid = false)
    {
        if (btn.Content is not Border border || border.Child is not TextBlock tb) return;
        border.Background = solid ? pal.AccentFill : (active ? pal.AccentSoft : pal.Bg);
        border.BorderBrush = (solid || active) ? pal.Accent : pal.Border;
        tb.Foreground = solid ? Brushes.White : (active ? pal.Accent : pal.Text);
        if (text is not null)
        {
            tb.Text = text;
        }
    }

    public static Button CreatePlainButton(UIElement content, Cursor? cursor = null)
    {
        var btn = new Button
        {
            Content = content,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Cursor = cursor ?? Cursors.Hand,
            Focusable = false
        };
        btn.Template = FlatButtonTemplate;
        return btn;
    }

    public static Button CreateFooterButton(
        UIElement content,
        string tooltip,
        bool active,
        WpfPalette pal,
        Action action)
    {
        var border = new Border
        {
            Background = active ? pal.AccentSoft : pal.Bg,
            BorderBrush = active ? pal.Accent : pal.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(6, 4, 6, 4),
            MinWidth = 30,
            MinHeight = 28,
            Child = content
        };
        var btn = CreatePlainButton(border);
        btn.ToolTip = tooltip;
        ToolTipService.SetShowDuration(btn, 8000);
        btn.Click += (_, _) => action();
        return btn;
    }

    /// <summary>One segment of the bordered View group in the reader toolbar.</summary>
    public static Button CreateGroupToggle(string text, WpfPalette pal, bool active, Action action)
    {
        var tb = new TextBlock
        {
            Text = text,
            FontFamily = DevaFont,
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = active ? pal.Accent : pal.Text,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        var border = new Border
        {
            Background = active ? pal.AccentSoft : Brushes.Transparent,
            Padding = new Thickness(10, 0, 10, 0),
            Child = tb
        };
        var btn = CreatePlainButton(border);
        btn.Click += (_, _) => action();
        return btn;
    }

    public static void UpdateGroupToggle(Button btn, WpfPalette pal, bool active)
    {
        if (btn.Content is not Border border || border.Child is not TextBlock tb) return;
        border.Background = active ? pal.AccentSoft : Brushes.Transparent;
        tb.Foreground = active ? pal.Accent : pal.Text;
    }

    public static Viewbox CreateGlobeIcon(Brush stroke, double size = 13)
    {
        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(new Ellipse
        {
            Width = 18,
            Height = 18,
            Stroke = stroke,
            StrokeThickness = 1.6,
            Fill = Brushes.Transparent
        });
        Canvas.SetLeft(canvas.Children[0], 3);
        Canvas.SetTop(canvas.Children[0], 3);

        var meridian = new Ellipse
        {
            Width = 8,
            Height = 18,
            Stroke = stroke,
            StrokeThickness = 1.6,
            Fill = Brushes.Transparent
        };
        Canvas.SetLeft(meridian, 8);
        Canvas.SetTop(meridian, 3);
        canvas.Children.Add(meridian);

        canvas.Children.Add(new Line { X1 = 3, Y1 = 12, X2 = 21, Y2 = 12, Stroke = stroke, StrokeThickness = 1.6 });

        return new Viewbox { Width = size, Height = size, Child = canvas };
    }

    /// <summary>The public GitHub mark, drawn as a filled path so no icon font is required.</summary>
    public static Viewbox CreateGitHubMark(Brush fill, double size = 14)
    {
        var path = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse(
                "M8 0C3.58 0 0 3.58 0 8c0 3.54 2.29 6.53 5.47 7.59.4.07.55-.17.55-.38 " +
                "0-.19-.01-.82-.01-1.49-2.01.37-2.53-.49-2.69-.94-.09-.23-.48-.94-.82-1.13-.28-.15-.68-.52-.01-.53 " +
                ".63-.01 1.08.58 1.23.82.72 1.21 1.87.87 2.33.66.07-.52.28-.87.51-1.07 " +
                "-1.78-.2-3.64-.89-3.64-3.95 0-.87.31-1.59.82-2.15-.08-.2-.36-1.02.08-2.12 " +
                "0 0 .67-.21 2.2.82.64-.18 1.32-.27 2-.27s1.36.09 2 .27c1.53-1.04 2.2-.82 2.2-.82 " +
                ".44 1.1.16 1.92.08 2.12.51.56.82 1.27.82 2.15 0 3.07-1.87 3.75-3.65 3.95 " +
                ".29.25.54.73.54 1.48 0 1.07-.01 1.93-.01 2.2 0 .21.15.46.55.38A8.01 8.01 0 0 0 16 8c0-4.42-3.58-8-8-8z"),
            Fill = fill,
            Stretch = Stretch.Uniform
        };
        return new Viewbox { Width = size, Height = size, Child = path };
    }

    public static FrameworkElement CreateSelectableDevaText(
        string text,
        double fontSize,
        double lineSpacing,
        FontWeight weight,
        Brush foreground)
    {
        var tb = new TextBox
        {
            Text = text,
            FontFamily = DevaFont,
            FontSize = fontSize,
            FontWeight = weight,
            Foreground = foreground,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            IsReadOnly = true,
            IsReadOnlyCaretVisible = false,
            IsUndoEnabled = false,
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            Padding = new Thickness(0),
            Margin = new Thickness(0),
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        TextBlock.SetLineHeight(tb, fontSize + lineSpacing + 4);
        TextBlock.SetLineStackingStrategy(tb, LineStackingStrategy.BlockLineHeight);
        return tb;
    }

    public static StackPanel CreateChunkedDevaText(
        string text,
        double fontSize,
        double lineSpacing,
        Brush foreground)
    {
        var panel = new StackPanel { Orientation = Orientation.Vertical };
        var chunks = DevaChunker.ChunkText(text, 2000);
        for (int i = 0; i < chunks.Count; i++)
        {
            // The break marks are put in after the match is found, never
            // before, or they would split the very word being marked.
            var el = CreateSelectableDevaText(DevaBreak.Breakable(chunks[i]), fontSize, lineSpacing, FontWeights.Normal, foreground);
            if (i + 1 < chunks.Count && el is FrameworkElement fe)
            {
                fe.Margin = new Thickness(0, 0, 0, lineSpacing + 6);
            }
            panel.Children.Add(el);
        }
        return panel;
    }

    /// <summary>
    /// The snippet with the searched words marked, counted code unit by code
    /// unit as the search counted them — so what is marked here is exactly
    /// what was found, bright yellow behind it, dark ink on it.
    /// </summary>
    public static TextBlock CreateHighlightedSnippet(string raw, WpfPalette pal, double fontSize = 14, string query = "")
    {
        var tb = new TextBlock
        {
            FontFamily = DevaFont,
            FontSize = fontSize,
            Foreground = pal.Text,
            TextWrapping = TextWrapping.Wrap
        };

        string needle = query.Trim();
        if (needle.Length < 2)
        {
            tb.Inlines.Add(new Run(raw));
            return tb;
        }

        var ranges = DevaSearch.Ranges(raw, needle);
        if (ranges.Count == 0)
        {
            tb.Inlines.Add(new Run(raw));
            return tb;
        }

        int cursor = 0;
        foreach (var (index, length) in ranges)
        {
            if (index > cursor) tb.Inlines.Add(new Run(raw[cursor..index]));
            tb.Inlines.Add(new Run(raw.Substring(index, length))
            {
                Background = Brushes.Yellow,
                Foreground = Brushes.Black
            });
            cursor = index + length;
        }
        if (cursor < raw.Length) tb.Inlines.Add(new Run(raw[cursor..]));

        return tb;
    }

    public static Viewbox CreateNamasteIcon(Brush stroke, double size = 16)
    {
        var vb = new Viewbox { Width = size, Height = size };
        var canvas = new Canvas { Width = 24, Height = 24 };
        var geom = Geometry.Parse(
            "M 10.8,3.2 L 10.8,15.8 L 6.2,17.8 L 4.4,14.6 L 7.1,12.8 L 9.1,4.4 C 9.3,3.6 10.0,3.2 10.8,3.2 Z " +
            "M 4.4,14.6 L 2.9,15.6 L 4.9,19.4 L 6.7,18.4 " +
            "M 13.2,3.2 L 13.2,15.8 L 17.8,17.8 L 19.6,14.6 L 16.9,12.8 L 14.9,4.4 C 14.7,3.6 14.0,3.2 13.2,3.2 Z " +
            "M 19.6,14.6 L 21.1,15.6 L 19.1,19.4 L 17.3,18.4");
        var path = new Path
        {
            Data = geom,
            Stroke = stroke,
            StrokeThickness = 1.65,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round
        };
        canvas.Children.Add(path);
        vb.Child = canvas;
        return vb;
    }
}

/// <summary>
/// Renders Devanagari prose with a lightweight TextBlock by default and swaps
/// to a selectable read-only TextBox on click so large chapters open instantly.
/// </summary>
internal sealed class SelectableDevaChunk : Grid
{
    public static readonly DependencyProperty HighlightQueryProperty = DependencyProperty.RegisterAttached(
        "HighlightQuery", typeof(string), typeof(SelectableDevaChunk),
        new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.Inherits, OnHighlightQueryChanged));

    public static void SetHighlightQuery(DependencyObject target, string value) => target.SetValue(HighlightQueryProperty, value);
    public static string GetHighlightQuery(DependencyObject target) => (string)target.GetValue(HighlightQueryProperty);

    private static void OnHighlightQueryChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        if (target is SelectableDevaChunk chunk && chunk._textBox is null) chunk.ShowTextBlock();
    }

    private readonly string _text;
    private readonly FontWeight _weight;
    private double _fontSize;
    private double _lineSpacing;
    private Brush _foreground;

    /// <summary>The words this chunk draws, so a search hit can be found in it.</summary>
    public string Text => _text;

    private TextBlock? _textBlock;
    private TextBox? _textBox;

    public SelectableDevaChunk(
        string text,
        double fontSize,
        double lineSpacing,
        FontWeight weight,
        Brush foreground)
    {
        _text = text;
        _fontSize = fontSize;
        _lineSpacing = lineSpacing;
        _weight = weight;
        _foreground = foreground;

        Background = Brushes.Transparent;
        Cursor = Cursors.IBeam;

        ShowTextBlock();
        MouseLeftButtonDown += OnChunkMouseLeftButtonDown;
    }

    public void UpdateStyle(double fontSize, double lineSpacing, Brush foreground)
    {
        bool sizeChanged = Math.Abs(_fontSize - fontSize) > 0.01 || Math.Abs(_lineSpacing - lineSpacing) > 0.01;
        _fontSize = fontSize;
        _lineSpacing = lineSpacing;
        _foreground = foreground;

        if (_textBlock is not null)
        {
            _textBlock.Foreground = foreground;
            if (sizeChanged)
            {
                _textBlock.FontSize = fontSize;
                _textBlock.LineHeight = fontSize + lineSpacing + 4;
            }
        }

        if (_textBox is not null)
        {
            _textBox.Foreground = foreground;
            if (sizeChanged)
            {
                _textBox.FontSize = fontSize;
                TextBlock.SetLineHeight(_textBox, fontSize + lineSpacing + 4);
            }
        }
    }

    private void ShowTextBlock()
    {
        _textBox = null;
        _textBlock = new TextBlock
        {
            FontFamily = UiHelpers.DevaFont,
            FontSize = _fontSize,
            FontWeight = _weight,
            Foreground = _foreground,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = _fontSize + _lineSpacing + 4,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };
        var needle = GetHighlightQuery(this).Trim();
        if (needle.Length < 2)
        {
            _textBlock.Text = DevaBreak.Breakable(_text);
        }
        else
        {
            // The break marks are put in after the match is found, never
            // before, or they would split the very word being marked.
            var ranges = DevaSearch.Ranges(_text, needle);
            if (ranges.Count == 0)
            {
                _textBlock.Text = DevaBreak.Breakable(_text);
            }
            else
            {
                int position = 0;
                foreach (var (match, length) in ranges)
                {
                    if (match > position) _textBlock.Inlines.Add(new Run(DevaBreak.Breakable(_text[position..match])));
                    _textBlock.Inlines.Add(new Run(_text.Substring(match, length))
                    {
                        Background = Brushes.Yellow,
                        Foreground = Brushes.Black
                    });
                    position = match + length;
                }
                if (position < _text.Length) _textBlock.Inlines.Add(new Run(DevaBreak.Breakable(_text[position..])));
            }
        }
        Children.Clear();
        Children.Add(_textBlock);
    }

    private void OnChunkMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_textBox is not null) return;

        var clickPoint = e.GetPosition(this);
        var tb = (TextBox)UiHelpers.CreateSelectableDevaText(
            _text,
            _fontSize,
            _lineSpacing,
            _weight,
            _foreground);

        tb.LostKeyboardFocus += (_, _) =>
        {
            if (tb.SelectionLength == 0)
            {
                ShowTextBlock();
            }
        };

        _textBox = tb;
        _textBlock = null;
        Children.Clear();
        Children.Add(tb);

        UpdateLayout();
        tb.Focus();
        int idx = tb.GetCharacterIndexFromPoint(clickPoint, snapToText: true);
        if (idx >= 0)
        {
            tb.CaretIndex = idx;
        }
    }
}

/// <summary>
/// Keeps overlay scrollbars hidden at rest and smoothly reveals them on hover, drag, or active scrolling.
/// </summary>
internal static class ScrollPeek
{
    private static bool _registered;

    public static readonly DependencyProperty AttachScrollBarProperty =
        DependencyProperty.RegisterAttached(
            "AttachScrollBar",
            typeof(bool),
            typeof(ScrollPeek),
            new PropertyMetadata(false, OnAttachScrollBarChanged));

    private static readonly DependencyProperty IsPeekingProperty =
        DependencyProperty.RegisterAttached("IsPeeking", typeof(bool), typeof(ScrollPeek), new PropertyMetadata(false));

    private static readonly DependencyProperty PeekTimerProperty =
        DependencyProperty.RegisterAttached("PeekTimer", typeof(DispatcherTimer), typeof(ScrollPeek), new PropertyMetadata(null));

    public static bool GetAttachScrollBar(DependencyObject obj) => (bool)obj.GetValue(AttachScrollBarProperty);
    public static void SetAttachScrollBar(DependencyObject obj, bool value) => obj.SetValue(AttachScrollBarProperty, value);

    public static void Register()
    {
        if (_registered) return;
        _registered = true;
        EventManager.RegisterClassHandler(
            typeof(ScrollViewer),
            ScrollViewer.ScrollChangedEvent,
            new ScrollChangedEventHandler(OnScrollViewerScrollChanged));
        EventManager.RegisterClassHandler(
            typeof(ScrollViewer),
            UIElement.PreviewMouseWheelEvent,
            new MouseWheelEventHandler(OnScrollViewerPreviewMouseWheel));
    }

    public static void AttachHorizontalTouchpadScroll(Window window)
    {
        window.SourceInitialized += (_, _) =>
        {
            if (PresentationSource.FromVisual(window) is not HwndSource source) return;
            source.AddHook((IntPtr _, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) =>
            {
                const int WM_MOUSEHWHEEL = 0x020E;
                if (msg != WM_MOUSEHWHEEL) return IntPtr.Zero;

                int rawDelta = (short)((wParam.ToInt64() >> 16) & 0xFFFF);
                if (rawDelta == 0) return IntPtr.Zero;

                long lp = lParam.ToInt64();
                int screenX = (short)(lp & 0xFFFF);
                int screenY = (short)((lp >> 16) & 0xFFFF);

                Point clientPt;
                try
                {
                    clientPt = window.PointFromScreen(new Point(screenX, screenY));
                }
                catch
                {
                    return IntPtr.Zero;
                }

                var hit = VisualTreeHelper.HitTest(window, clientPt)?.VisualHit;
                var sv = FindHorizontalScrollViewer(hit);
                if (sv is not null)
                {
                    double next = Math.Clamp(sv.HorizontalOffset + (rawDelta * 0.55), 0, sv.ScrollableWidth);
                    sv.ScrollToHorizontalOffset(next);
                    handled = true;
                }
                return IntPtr.Zero;
            });
        };
    }

    private static ScrollViewer? FindHorizontalScrollViewer(DependencyObject? node)
    {
        while (node is not null)
        {
            if (node is ScrollViewer sv &&
                sv.HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled &&
                sv.ScrollableWidth > 0)
            {
                return sv;
            }
            node = node is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(node)
                : LogicalTreeHelper.GetParent(node);
        }
        return null;
    }

    private static void OnScrollViewerPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ScrollViewer sv) return;
        if (sv.VerticalScrollBarVisibility == ScrollBarVisibility.Disabled &&
            sv.HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled &&
            sv.ScrollableWidth > 0)
        {
            double next = Math.Clamp(sv.HorizontalOffset - (e.Delta * 0.65), 0, sv.ScrollableWidth);
            sv.ScrollToHorizontalOffset(next);
            e.Handled = true;
        }
    }

    private static void OnAttachScrollBarChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ScrollBar sb || e.NewValue is not true) return;
        sb.MouseEnter += (_, _) => UpdateOpacity(sb);
        sb.MouseLeave += (_, _) => UpdateOpacity(sb);
        sb.IsMouseCaptureWithinChanged += (_, _) => UpdateOpacity(sb);
        sb.Unloaded += (_, _) =>
        {
            if (sb.GetValue(PeekTimerProperty) is DispatcherTimer timer)
            {
                timer.Stop();
            }
        };
    }

    private static void OnScrollViewerScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (sender is not ScrollViewer sv) return;

        if (Math.Abs(e.VerticalChange) > 0.5 &&
            sv.Template?.FindName("PART_VerticalScrollBar", sv) is ScrollBar vsb)
        {
            Peek(vsb);
        }

        if (Math.Abs(e.HorizontalChange) > 0.5 &&
            sv.Template?.FindName("PART_HorizontalScrollBar", sv) is ScrollBar hsb)
        {
            Peek(hsb);
        }
    }

    private static void Peek(ScrollBar sb)
    {
        sb.SetValue(IsPeekingProperty, true);
        UpdateOpacity(sb);

        if (sb.GetValue(PeekTimerProperty) is not DispatcherTimer timer)
        {
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1100) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                sb.SetValue(IsPeekingProperty, false);
                UpdateOpacity(sb);
            };
            sb.SetValue(PeekTimerProperty, timer);
        }

        timer.Stop();
        timer.Start();
    }

    private static void UpdateOpacity(ScrollBar sb)
    {
        bool hoverOrDrag = sb.IsMouseOver || sb.IsMouseCaptureWithin;
        bool peeking = (bool)sb.GetValue(IsPeekingProperty);
        double target = hoverOrDrag ? 0.92 : (peeking ? 0.50 : 0.0);
        var duration = TimeSpan.FromMilliseconds(target > 0 ? 120 : 350);
        var anim = new DoubleAnimation(target, duration)
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        sb.BeginAnimation(UIElement.OpacityProperty, anim);
    }
}
