using System.Diagnostics;
using System.Net;
using System.Text.Json;

namespace AdvaitaGranthaaH.Core;

/// <summary>A newer compatible release, with its installer and checksum list.</summary>
public sealed record AvailableUpdate(
    GitHubRelease Release,
    AppVersion Version,
    ReleaseAsset SetupAsset,
    ReleaseAsset ChecksumsAsset);

public sealed class UpdateException(string message) : Exception(message)
{
    public static UpdateException Offline() => new("The update server could not be reached.");
    public static UpdateException Http(int code) => new($"The update server returned HTTP {code}.");
    public static UpdateException Unauthorized() => new("This update channel is private. A test feed must be configured.");
    public static UpdateException NotFound() => new("No releases were found for this update channel.");
    public static UpdateException MalformedRelease() => new("The release information could not be read.");
    public static UpdateException ChecksumListMissing() => new("The release does not contain SHA256SUMS.txt.");
    public static UpdateException ChecksumMissing(string name) => new($"SHA256SUMS.txt has no entry for {name}.");
    public static UpdateException ChecksumMismatch(string expected, string actual) =>
        new($"Checksum mismatch: expected {expected}, got {actual}.");
}

/// <summary>
/// The check half of the updater: ask GitHub for the latest release, keep
/// only a newer one on this channel that carries the Windows installer and
/// the checksum list, exactly as the macOS updater does for its DMG.
/// </summary>
public sealed class UpdateChecker
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly UpdateConfig _config;
    private readonly HttpClient _http;

    public UpdateChecker(UpdateConfig config, HttpClient? http = null)
    {
        _config = config;
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    }

    /// <summary>Returns a newer compatible release, or `null` when the
    /// running build is current (or the release is the other channel's).</summary>
    public async Task<AvailableUpdate?> CheckAsync(CancellationToken cancellationToken = default)
    {
        string json;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, _config.ReleasesLatestUrl);
            request.Headers.TryAddWithoutValidation("Accept", "application/vnd.github+json");
            request.Headers.TryAddWithoutValidation("User-Agent", _config.UserAgent);
            using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if ((int)response.StatusCode is 401 or 403) throw UpdateException.Unauthorized();
            if (response.StatusCode == HttpStatusCode.NotFound) throw UpdateException.NotFound();
            if (!response.IsSuccessStatusCode) throw UpdateException.Http((int)response.StatusCode);
            json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException)
        {
            throw UpdateException.Offline();
        }
        catch (TaskCanceledException)
        {
            throw UpdateException.Offline();
        }

        GitHubRelease release;
        try
        {
            release = JsonSerializer.Deserialize<GitHubRelease>(json, JsonOptions) ?? throw UpdateException.MalformedRelease();
        }
        catch (JsonException)
        {
            throw UpdateException.MalformedRelease();
        }

        if (release.Draft) return null;
        if (!_config.Channel.IsCompatible(release.TagName)) return null;

        var version = AppVersion.Parse(release.TagName)
            ?? throw new UpdateException($"Invalid version: {release.TagName}");
        if (version <= _config.CurrentVersion) return null;

        var setup = release.Assets.FirstOrDefault(a => _config.Channel.IsCompatibleSetup(a.Name));
        if (setup is null) return null;
        var sums = release.Assets.FirstOrDefault(a => a.Name == "SHA256SUMS.txt")
            ?? throw UpdateException.ChecksumListMissing();

        return new AvailableUpdate(release, version, setup, sums);
    }

    public async Task<string> FetchChecksumsAsync(AvailableUpdate update, CancellationToken cancellationToken = default)
    {
        string? url = update.ChecksumsAsset.Url;
        if (string.IsNullOrEmpty(url)) throw UpdateException.ChecksumListMissing();
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("User-Agent", _config.UserAgent);
            using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) throw UpdateException.Http((int)response.StatusCode);
            return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException)
        {
            throw UpdateException.Offline();
        }
    }
}

/// <summary>SHA-256 of a downloaded file, chunk by chunk.</summary>
public static class FileHasher
{
    public static async Task<string> Sha256HexAsync(string path, CancellationToken cancellationToken = default)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, useAsync: true);
        using var sha = System.Security.Cryptography.SHA256.Create();
        byte[] hash = await sha.ComputeHashAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>Verifies the file against the expected digest; throws on mismatch.</summary>
    public static async Task<string> VerifyAsync(string path, string expectedHex, CancellationToken cancellationToken = default)
    {
        string actual = await Sha256HexAsync(path, cancellationToken).ConfigureAwait(false);
        if (!string.Equals(actual, expectedHex, StringComparison.OrdinalIgnoreCase))
        {
            throw UpdateException.ChecksumMismatch(expectedHex.ToLowerInvariant(), actual);
        }
        return actual;
    }
}

/// <summary>Downloads the setup exe, reporting 0...1 progress.</summary>
public sealed class UpdateDownloader(HttpClient? http = null)
{
    private readonly HttpClient _http = http ?? new HttpClient { Timeout = TimeSpan.FromMinutes(30) };

    public async Task DownloadAsync(
        string url,
        string destinationPath,
        IProgress<double>? progress = null,
        string userAgent = "AdvaitaGranthaaH",
        CancellationToken cancellationToken = default)
    {
        string? dir = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new UpdateException($"Download failed: {ex.Message}");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode) throw UpdateException.Http((int)response.StatusCode);
            long total = response.Content.Headers.ContentLength ?? -1;
            await using var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await using var file = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20, useAsync: true);
            var buffer = new byte[1 << 16];
            long written = 0;
            int read;
            while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
            {
                await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                written += read;
                if (total > 0) progress?.Report(Math.Clamp(written / (double)total, 0, 1));
            }
        }
    }
}

/// <summary>
/// Launches the verified installer once the app has let go of its files:
/// a detached copy of this process waits for this process to exit, then
/// runs setup silent (Inno keeps the install directory, shortcuts and
/// uninstaller; the model's files are left alone) and relaunches the app.
/// The helper deletes itself and the downloaded setup when it is done.
/// </summary>
public static class UpdateInstaller
{
    public static async Task LaunchAsync(string setupPath, string logPath, CancellationToken cancellationToken = default)
    {
        string helperPath = Path.Combine(Path.GetTempPath(), $"AdvaitaGranthaahUpdate-{Guid.NewGuid():N}.exe");
        string script = BuildHelperScript(setupPath, logPath);
        await File.WriteAllTextAsync(helperPath, script, cancellationToken).ConfigureAwait(false);

        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c \"\"{helperPath}\"\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        Process.Start(psi);
    }

    /// <summary>The batch script the detached helper runs: wait for the app,
    /// install, relaunch, clean up. Public so the tests can read it.</summary>
    public static string BuildHelperScript(string setupPath, string logPath)
    {
        string appExe = Process.GetCurrentProcess().MainModule?.FileName ?? "AdvaitaGranthaaH.exe";
        string appDir = Path.GetDirectoryName(appExe) ?? "";
        string pid = Environment.ProcessId.ToString();
        string setupDir = Path.GetDirectoryName(setupPath) ?? Path.GetTempPath();
        return $"""
            @echo off
            setlocal
            > "{logPath}" echo waiting for pid {pid}
            :waitloop
            tasklist /FI "PID eq {pid}" 2>NUL | find "{pid}" >NUL
            if not errorlevel 1 (
              ping 127.0.0.1 -n 2 >NUL
              goto waitloop
            )
            >> "{logPath}" echo installing "{setupPath}"
            "{setupPath}" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART >> "{logPath}" 2>&1
            >> "{logPath}" echo exited %ERRORLEVEL%
            if exist "{appExe}" (
              start "" "{appExe}"
            )
            del "%~f0" >NUL 2>&1
            rmdir /S /Q "{setupDir}" >NUL 2>&1
            endlocal
            """;
    }
}
