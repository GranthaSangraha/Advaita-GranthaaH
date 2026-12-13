using System.Windows;
using System.Windows.Media;
using AdvaitaGranthaaH.Core;

namespace AdvaitaGranthaaH.Wpf;

public partial class App : Application
{
    private AppDatabase? _sharedDb;

    private void OnAppStartup(object sender, StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, exArgs) =>
        {
            MessageBox.Show(
                exArgs.Exception.Message,
                L.T("अद्वैतग्रन्थाः — त्रुटिः", "Advaita GranthaaH — Error"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            exArgs.Handled = true;
        };

        if (!Resources.Contains("DevaFont"))
        {
            Resources["DevaFont"] = UiHelpers.DevaFont;
        }
        ScrollPeek.Register();

        try
        {
            _sharedDb = new AppDatabase();
            var win = OpenNewMainWindow();
            // The updater, shared by every window, checks quietly when due.
            if (win is MainWindow main) main.AutoCheckForUpdates();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                L.T("अद्वैतग्रन्थाः — आरम्भत्रुटिः", "Advaita GranthaaH — Startup error"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    public MainWindow? OpenNewMainWindow()
    {
        if (_sharedDb is null) return null;
        var state = new AppState(_sharedDb);
        // The page's face, from the reader's own choice, before anything is drawn.
        UiHelpers.DevaFamily = state.Prefs.GranthaFont
            ? new FontFamily(new Uri("pack://application:,,,/"), "./Fonts/#Noto Serif Devanagari")
            : new FontFamily("Nirmala UI, Sanskrit Text, Mangal, Segoe UI");
        Resources["DevaFont"] = UiHelpers.DevaFamily;
        var win = new MainWindow(state, this);
        win.Show();
        return win;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _sharedDb?.Dispose();
        base.OnExit(e);
    }
}
