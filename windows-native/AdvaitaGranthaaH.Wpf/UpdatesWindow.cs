using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Effects;
using AdvaitaGranthaaH.Core;

namespace AdvaitaGranthaaH.Wpf;

/// <summary>
/// The Updates window: the Windows counterpart of macOS's
/// UpdateSettingsView — auto-check toggle and frequency, current version,
/// Check now, Download &amp; Install with progress, SHA-256 verify, Skip,
/// and (for testing only) a local feed override. Off by default to keep the
/// 100% offline promise; the opt-in only ever contacts GitHub.
/// </summary>
internal sealed class UpdatesWindow : Window
{
    private readonly UpdateManager _updates;
    private readonly WpfPalette _pal;

    private readonly TextBlock _versionText;
    private readonly CheckBox _autoCheckBox;
    private readonly ComboBox _intervalBox;
    private readonly TextBlock _statusText;
    private readonly ProgressBar _progressBar;
    private readonly Button _checkBtn;
    private readonly Button _installBtn;
    private readonly Button _skipBtn;
    private readonly Button _unskipBtn;
    private readonly StackPanel _testFeedStack;
    private readonly TextBox _feedBox;

    public UpdatesWindow(UpdateManager updates, WpfPalette pal)
    {
        _updates = updates;
        _pal = pal;

        Title = L.T("अद्यतनानि", "Updates");
        Width = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;

        var root = new StackPanel { Margin = new Thickness(22) };

        var header = new TextBlock
        {
            Text = L.T("अद्यतनानि", "Updates"),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 22,
            FontWeight = FontWeights.Bold,
            Foreground = pal.Text
        };
        root.Children.Add(header);

        _versionText = new TextBlock
        {
            FontFamily = UiHelpers.DevaFont,
            FontSize = 12,
            Foreground = pal.Muted,
            Margin = new Thickness(0, 4, 0, 0)
        };
        root.Children.Add(_versionText);
        root.Children.Add(Divider());

        _autoCheckBox = new CheckBox
        {
            FontFamily = UiHelpers.DevaFont,
            FontSize = 13,
            Foreground = pal.Text,
            Margin = new Thickness(0, 12, 0, 0)
        };
        _autoCheckBox.Content = new StackPanel
        {
            Children =
            {
                new TextBlock
                {
                    Text = L.T("स्वतः अद्यतनान्वेषणम्", "Check for updates automatically"),
                    FontFamily = UiHelpers.DevaFont,
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = pal.Text
                },
                new TextBlock
                {
                    Text = L.T("पूर्णतया अन्तर्जालरहितत्वाभिवचनस्य रक्षणाय इदं पूर्वनिर्धारितरूपेण निष्क्रियम् । सक्रिये सति अनुप्रयोगः केवलं GitHub संपर्कं करोति — न किञ्चित् दूरमापनम्, न अन्ये जालनिर्देशाः ।",
                               "Off by default to keep the 100% offline promise. When enabled, the app only contacts GitHub to check for and download releases — no telemetry or other network calls."),
                    FontFamily = UiHelpers.DevaFont,
                    FontSize = 11,
                    Foreground = pal.Muted,
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 480
                }
            }
        };
        _autoCheckBox.Checked += (_, _) => { _updates.AutoCheck = true; Refresh(); };
        _autoCheckBox.Unchecked += (_, _) => { _updates.AutoCheck = false; Refresh(); };
        root.Children.Add(_autoCheckBox);

        var intervalRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        intervalRow.Children.Add(new TextBlock
        {
            Text = L.T("आवृत्तिः", "Frequency"),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 13,
            Foreground = pal.Text,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        });
        _intervalBox = new ComboBox
        {
            FontFamily = UiHelpers.DevaFont,
            FontSize = 13,
            Width = 180
        };
        _intervalBox.Items.Add(new ComboBoxItem { Content = L.T("प्रतिदिनम्", "Daily"), Tag = 24 });
        _intervalBox.Items.Add(new ComboBoxItem { Content = L.T("साप्ताहिकम्", "Weekly"), Tag = 168 });
        _intervalBox.Items.Add(new ComboBoxItem { Content = L.T("केवलं हस्तेन", "Manual only"), Tag = 0 });
        _intervalBox.SelectionChanged += (_, _) =>
        {
            if (_intervalBox.SelectedItem is ComboBoxItem item && item.Tag is int hours)
            {
                _updates.IntervalHours = hours;
            }
        };
        intervalRow.Children.Add(_intervalBox);
        root.Children.Add(intervalRow);
        root.Children.Add(Divider());

        _statusText = new TextBlock
        {
            FontFamily = UiHelpers.DevaFont,
            FontSize = 13,
            Foreground = pal.Text,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 12, 0, 0)
        };
        root.Children.Add(_statusText);

        _progressBar = new ProgressBar
        {
            Height = 6,
            Maximum = 100,
            Margin = new Thickness(0, 8, 0, 0),
            Visibility = Visibility.Collapsed
        };
        root.Children.Add(_progressBar);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        _checkBtn = UiHelpers.CreatePillButton(L.T("अद्यतनं पश्य", "Check now"), pal, active: false);
        _checkBtn.Click += async (_, _) => await _updates.CheckAsync(userInitiated: true);
        buttons.Children.Add(_checkBtn);

        _installBtn = UiHelpers.CreatePillButton(L.T("अवतारय, संस्थापय", "Download & Install"), pal, active: true, solid: true);
        _installBtn.Margin = new Thickness(8, 0, 0, 0);
        _installBtn.Click += async (_, _) =>
        {
            if (_updates.Available is { } update) await _updates.DownloadAndInstallAsync(update);
        };
        buttons.Children.Add(_installBtn);

        _skipBtn = UiHelpers.CreatePillButton(L.T("अग्रेसरय", "Skip"), pal, active: false);
        _skipBtn.Margin = new Thickness(8, 0, 0, 0);
        _skipBtn.Click += (_, _) =>
        {
            if (_updates.Available is { } update) _updates.Skip(update);
        };
        buttons.Children.Add(_skipBtn);
        root.Children.Add(buttons);

        _unskipBtn = UiHelpers.CreatePillButton("", pal, active: false, fontSize: 11);
        _unskipBtn.Margin = new Thickness(0, 8, 0, 0);
        _unskipBtn.Click += (_, _) => { _updates.ClearSkippedVersion(); Refresh(); };
        root.Children.Add(_unskipBtn);

        // Test feed: a local override for end-to-end testing. The stable app
        // here reads it only when it is set.
        _testFeedStack = new StackPanel { Margin = new Thickness(0, 16, 0, 0) };
        _testFeedStack.Children.Add(new TextBlock
        {
            Text = L.T("परीक्षणस्रोतः", "Test feed"),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = pal.Text
        });
        _testFeedStack.Children.Add(new TextBlock
        {
            Text = L.T("स्थानीयस्रोतं प्रति अन्वेषणं निर्दिशितुं शक्यते । 127.0.0.1 उपयुज्यताम् ।",
                       "Point checks at a local feed. Use 127.0.0.1."),
            FontFamily = UiHelpers.DevaFont,
            FontSize = 11,
            Foreground = pal.Muted,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 480,
            Margin = new Thickness(0, 2, 0, 6)
        });
        _feedBox = new TextBox
        {
            FontFamily = UiHelpers.DevaFont,
            FontSize = 12,
            Text = ""
        };
        _testFeedStack.Children.Add(_feedBox);
        var feedButtons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        var applyBtn = UiHelpers.CreatePillButton(L.T("योजयतु", "Apply"), pal, active: false);
        applyBtn.Click += (_, _) =>
        {
            _updates.ApplyTestFeed(_feedBox.Text);
            RefreshStatus();
        };
        feedButtons.Children.Add(applyBtn);
        var resetBtn = UiHelpers.CreatePillButton(L.T("स्वच्छम्", "Reset"), pal, active: false);
        resetBtn.Margin = new Thickness(8, 0, 0, 0);
        resetBtn.Click += (_, _) =>
        {
            _updates.ResetTestFeed();
            _feedBox.Text = "";
            RefreshStatus();
        };
        feedButtons.Children.Add(resetBtn);
        _testFeedStack.Children.Add(feedButtons);
        root.Children.Add(_testFeedStack);

        Background = pal.Bg;
        Foreground = pal.Text;
        Content = root;

        _updates.PropertyChanged += OnUpdatesChanged;
        Closed += (_, _) => _updates.PropertyChanged -= OnUpdatesChanged;

        Refresh();
    }

    private Border Divider() => new()
    {
        Height = 1,
        Background = _pal.Border,
        Margin = new Thickness(0, 12, 0, 0)
    };

    private void OnUpdatesChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => Refresh();

    private void Refresh()
    {
        _versionText.Text = L.T($"वर्तमानसंस्करणम्: {_updates.CurrentVersion}", $"Current version: {_updates.CurrentVersion}");
        _autoCheckBox.IsChecked = _updates.AutoCheck;
        _intervalBox.IsEnabled = _updates.AutoCheck;
        foreach (ComboBoxItem item in _intervalBox.Items)
        {
            if (item.Tag is int hours && hours == _updates.IntervalHours)
            {
                _intervalBox.SelectedItem = item;
                break;
            }
        }
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        var phase = _updates.Phase;
        _statusText.Foreground = _pal.Text;
        switch (phase)
        {
            case UpdateManager.PhaseKind.Idle:
                _statusText.Text = L.T("स्थितिः: सिद्धम्", "Status: Ready");
                break;
            case UpdateManager.PhaseKind.Checking:
                _statusText.Text = L.T("अन्वेषणं प्रचलति…", "Checking…");
                break;
            case UpdateManager.PhaseKind.UpToDate:
                _statusText.Text = L.T("अद्यतनं नास्ति ।", "You're up to date.")
                    + (_updates.LastChecked is { } last
                        ? $"\n{L.T("अन्तिमं जाँचः", "Last checked")} {last.LocalDateTime:g}"
                        : "");
                break;
            case UpdateManager.PhaseKind.Available:
                if (_updates.Available is { } update)
                {
                    _statusText.Foreground = _pal.Accent;
                    _statusText.Text = L.T($"नूतनं संस्करणम् उपलब्धम्: {update.Version.Raw}",
                                           $"Update available: {update.Version.Raw}")
                        + $"\n{update.SetupAsset.Name} · {SizeText(update.SetupAsset.Size)}";
                }
                break;
            case UpdateManager.PhaseKind.Downloading:
                _statusText.Text = L.T($"अवतरणं प्रचलति… {L.Num((int)(_updates.Progress * 100))}%",
                                       $"Downloading… {(int)(_updates.Progress * 100)}%");
                break;
            case UpdateManager.PhaseKind.Verifying:
                _statusText.Text = L.T("सत्यापनम् (SHA-256)…", "Verifying (SHA-256)…");
                break;
            case UpdateManager.PhaseKind.Installing:
                _statusText.Text = L.T("संस्थापनम् — पुनः आरम्भः भविष्यति…", "Installing — the app will relaunch…");
                break;
            case UpdateManager.PhaseKind.Failed:
                _statusText.Foreground = System.Windows.Media.Brushes.Red;
                _statusText.Text = L.T("त्रुटिः", "Error") + $"\n{_updates.Error ?? ""}";
                break;
        }

        _progressBar.Visibility = phase == UpdateManager.PhaseKind.Downloading ? Visibility.Visible : Visibility.Collapsed;
        _progressBar.Value = _updates.Progress * 100;
        _checkBtn.IsEnabled = !_updates.IsBusy;
        _installBtn.Visibility = phase == UpdateManager.PhaseKind.Available ? Visibility.Visible : Visibility.Collapsed;
        _skipBtn.Visibility = phase == UpdateManager.PhaseKind.Available ? Visibility.Visible : Visibility.Collapsed;

        if (!string.IsNullOrEmpty(_updates.SkippedVersion))
        {
            _unskipBtn.Visibility = Visibility.Visible;
            UiHelpers.UpdatePillButton(_unskipBtn,
                L.T($"अग्रेसृतं संस्करणं पुनः सक्रियं करोतु ({_updates.SkippedVersion})",
                    $"Un-skip version {_updates.SkippedVersion}"), _pal, active: false);
        }
        else
        {
            _unskipBtn.Visibility = Visibility.Collapsed;
        }
    }

    private static string SizeText(long? size)
    {
        if (size is null) return "—";
        double bytes = size.Value;
        string[] units = ["B", "KB", "MB", "GB"];
        int unit = 0;
        while (bytes >= 1024 && unit < units.Length - 1) { bytes /= 1024; unit++; }
        return $"{bytes:0.#} {units[unit]}";
    }
}
