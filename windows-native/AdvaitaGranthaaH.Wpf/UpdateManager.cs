using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using AdvaitaGranthaaH.Core;

namespace AdvaitaGranthaaH.Wpf;

/// <summary>
/// The updater's state machine, the Windows counterpart of macOS's
/// UpdateManager: auto-checks when due (off by default, as the offline
/// promise asks), manual checks, download with progress, SHA-256 verify
/// against the release's SHA256SUMS.txt, then a silent reinstall of the
/// verified setup exe with a relaunch. Background checks fail silently.
/// </summary>
internal sealed class UpdateManager : INotifyPropertyChanged
{
    internal enum PhaseKind { Idle, Checking, UpToDate, Available, Downloading, Verifying, Installing, Failed }

    private readonly AppState _state;
    private readonly string _cacheRoot;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private PhaseKind _phase = PhaseKind.Idle;
    private AvailableUpdate? _available;
    private double _progress;
    private string? _error;
    private DateTimeOffset? _lastChecked;
    private CancellationTokenSource? _cts;

    public UpdateManager(AppState state)
    {
        _state = state;
        string cache = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AdvaitaGranthaaH", "updates");
        _cacheRoot = cache;
        LoadLastChecked();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string CurrentVersion =>
        AppVersion.Parse(typeof(UpdateManager).Assembly.GetName().Version?.ToString(3) ?? "0.0.0")?.Raw ?? "0.0.0";

    public PhaseKind Phase => _phase;
    public AvailableUpdate? Available => _available;
    public double Progress => _progress;
    public string? Error => _error;
    public DateTimeOffset? LastChecked => _lastChecked;
    public bool IsBusy => _phase is PhaseKind.Checking or PhaseKind.Downloading or PhaseKind.Verifying or PhaseKind.Installing;

    public bool AutoCheck
    {
        get => _state.Prefs.UpdateAutoCheck;
        set { _state.Prefs.UpdateAutoCheck = value; _state.SavePrefs(); OnPropertyChanged(); }
    }

    public int IntervalHours
    {
        get => _state.Prefs.UpdateIntervalHours;
        set
        {
            _state.Prefs.UpdateIntervalHours = value is 24 or 168 or 0 ? value : 24;
            _state.SavePrefs();
            OnPropertyChanged();
        }
    }

    public string? SkippedVersion => _state.Prefs.UpdateSkippedVersion;

    private void LoadLastChecked()
    {
        double? unix = _state.Prefs.UpdateLastCheckAtUnix;
        if (unix is { } seconds)
        {
            _lastChecked = DateTimeOffset.FromUnixTimeSeconds((long)seconds);
        }
    }

    private void MarkChecked()
    {
        _lastChecked = DateTimeOffset.UtcNow;
        _state.Prefs.UpdateLastCheckAtUnix = _lastChecked.Value.ToUnixTimeSeconds();
        _state.SavePrefs();
    }

    public bool ShouldAutoCheck(DateTimeOffset now)
    {
        if (!AutoCheck || IntervalHours <= 0) return false;
        var last = _lastChecked;
        if (last is null) return true;
        return now - last.Value >= TimeSpan.FromHours(IntervalHours);
    }

    public void AutoCheckIfDue()
    {
        if (!ShouldAutoCheck(DateTimeOffset.UtcNow)) return;
        _ = CheckAsync(userInitiated: false);
    }

    public async Task CheckAsync(bool userInitiated)
    {
        if (!await _gate.WaitAsync(0).ConfigureAwait(false)) return;
        try
        {
            if (userInitiated) SetPhase(PhaseKind.Checking);
            _cts = new CancellationTokenSource();
            var config = UpdateConfig.Configured(CurrentVersion, _state.Prefs.UpdateFeedBaseUrl);
            var checker = new UpdateChecker(config);
            var update = await checker.CheckAsync(_cts.Token).ConfigureAwait(false);

            MarkChecked();
            if (update is not null)
            {
                if (!userInitiated && IsSkipped(update.Version))
                {
                    SetPhase(PhaseKind.Idle);
                }
                else
                {
                    _available = update;
                    SetPhase(PhaseKind.Available);
                }
            }
            else
            {
                SetPhase(PhaseKind.UpToDate);
            }
        }
        catch (Exception ex) when (ex is UpdateException or OperationCanceledException)
        {
            if (userInitiated)
            {
                _error = ex is OperationCanceledException ? "Check cancelled." : ex.Message;
                SetPhase(PhaseKind.Failed);
            }
            else
            {
                SetPhase(PhaseKind.Idle);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DownloadAndInstallAsync(AvailableUpdate update)
    {
        if (!await _gate.WaitAsync(0).ConfigureAwait(false)) return;
        string? workDir = null;
        try
        {
            string? url = update.SetupAsset.Url;
            if (string.IsNullOrEmpty(url))
            {
                _error = "The release has no download URL.";
                SetPhase(PhaseKind.Failed);
                return;
            }

            workDir = Path.Combine(_cacheRoot, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workDir);
            string setupPath = Path.Combine(workDir, update.SetupAsset.Name);
            _progress = 0;
            SetPhase(PhaseKind.Downloading);
            _cts = new CancellationTokenSource();

            var config = UpdateConfig.Configured(CurrentVersion, _state.Prefs.UpdateFeedBaseUrl);
            var progress = new Progress<double>(p =>
            {
                _progress = p;
                OnPropertyChanged(nameof(Progress));
            });
            var downloader = new UpdateDownloader();
            await downloader.DownloadAsync(url, setupPath, progress, config.UserAgent, _cts.Token)
                .ConfigureAwait(false);

            SetPhase(PhaseKind.Verifying);
            var checker = new UpdateChecker(config);
            string sums = await checker.FetchChecksumsAsync(update, _cts.Token).ConfigureAwait(false);
            string expected = ChecksumFile.DigestFor(update.SetupAsset.Name, sums)
                ?? throw UpdateException.ChecksumMissing(update.SetupAsset.Name);
            await FileHasher.VerifyAsync(setupPath, expected, _cts.Token).ConfigureAwait(false);

            SetPhase(PhaseKind.Installing);
            string log = Path.Combine(_cacheRoot, "install.log");
            await UpdateInstaller.LaunchAsync(setupPath, log, _cts.Token).ConfigureAwait(false);

            // Give the detached helper a beat to start before the app exits.
            await Task.Delay(400, _cts.Token).ConfigureAwait(false);
            await Application.Current.Dispatcher.InvokeAsync(() => Application.Current.Shutdown());
        }
        catch (Exception ex) when (ex is UpdateException or OperationCanceledException or IOException)
        {
            // Never leave a partially downloaded or unverified setup behind.
            try { if (workDir is not null) Directory.Delete(workDir, recursive: true); }
            catch { /* best effort */ }
            _error = ex is OperationCanceledException ? "Cancelled." : ex.Message;
            SetPhase(PhaseKind.Failed);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Skip(AvailableUpdate update)
    {
        _state.Prefs.UpdateSkippedVersion = update.Version.Raw;
        _state.SavePrefs();
        OnPropertyChanged(nameof(SkippedVersion));
        SetPhase(PhaseKind.UpToDate);
    }

    public void ClearSkippedVersion()
    {
        _state.Prefs.UpdateSkippedVersion = null;
        _state.SavePrefs();
        OnPropertyChanged(nameof(SkippedVersion));
    }

    public void ApplyTestFeed(string feedBaseUrl)
    {
        string trimmed = feedBaseUrl.Trim();
        _state.Prefs.UpdateFeedBaseUrl = trimmed.Length == 0 ? null : trimmed;
        _state.Prefs.UpdateLastCheckAtUnix = null;
        _lastChecked = null;
        _state.SavePrefs();
        SetPhase(PhaseKind.Idle);
        OnPropertyChanged(nameof(LastChecked));
    }

    public void ResetTestFeed() => ApplyTestFeed("");

    private bool IsSkipped(AppVersion version)
    {
        var skipped = AppVersion.Parse(_state.Prefs.UpdateSkippedVersion);
        return skipped is not null
            && skipped.Major == version.Major
            && skipped.Minor == version.Minor
            && skipped.Patch == version.Patch
            && skipped.Prerelease == version.Prerelease;
    }

    private void SetPhase(PhaseKind phase)
    {
        _phase = phase;
        OnPropertyChanged(nameof(Phase));
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(Available));
        OnPropertyChanged(nameof(Error));
        OnPropertyChanged(nameof(LastChecked));
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>
/// process-wide updater, one for the app so every reader window shares its
/// answer — checked once, offered everywhere, installed from any window.
/// </summary>
internal static class SharedUpdates
{
    private static UpdateManager? _manager;

    public static UpdateManager For(AppState state) => _manager ??= new UpdateManager(state);
}
