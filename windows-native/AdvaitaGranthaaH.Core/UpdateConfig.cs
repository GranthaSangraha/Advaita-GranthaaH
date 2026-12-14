using System.Text.Json.Serialization;

namespace AdvaitaGranthaaH.Core;

/// <summary>Which release stream this build belongs to.
///
/// The `-temp` builds must never offer a stable release (and vice versa), so
/// the channel is checked against both the release tag and the asset
/// filename — the same rule the macOS updater uses, for the setup exe.
/// </summary>
public enum UpdateChannel
{
    Stable,
    Temp
}

public static class UpdateChannelExtensions
{
    public static bool IsTemp(this UpdateChannel channel) => channel == UpdateChannel.Temp;

    public static bool IsCompatible(this UpdateChannel channel, string tagName)
    {
        string tag = tagName.ToLowerInvariant();
        return tag.Contains("-temp") == channel.IsTemp();
    }

    /// <summary>True when `name` looks like the Windows installer for this channel.</summary>
    public static bool IsCompatibleSetup(this UpdateChannel channel, string name)
    {
        string lower = name.ToLowerInvariant();
        if (!lower.EndsWith("_win-x64-setup.exe")) return false;
        return lower.Contains("-temp") == channel.IsTemp();
    }
}

public sealed class UpdateConfig
{
    public required UpdateChannel Channel { get; init; }
    /// <summary>`owner/name` of the GitHub repository that publishes releases.</summary>
    public required string Repo { get; init; }
    public string ApiBaseUrl { get; init; } = "https://api.github.com";
    /// <summary>Optional override used by a local end-to-end test feed. When
    /// set, the GitHub API path is appended to this base instead.</summary>
    public string? FeedBaseUrl { get; init; }
    public required AppVersion CurrentVersion { get; init; }
    public required string UserAgent { get; init; }

    public string ReleasesLatestUrl
    {
        get
        {
            string baseUrl = (FeedBaseUrl ?? ApiBaseUrl).TrimEnd('/');
            var parts = Repo.Split('/', 2);
            string repoPath = parts.Length == 2 ? $"{parts[0]}/{parts[1]}" : Repo;
            return $"{baseUrl}/repos/{repoPath}/releases/latest";
        }
    }

    /// <summary>The configuration for this build: the running version, the
    /// stable channel, and the test-feed override from the prefs when set.</summary>
    public static UpdateConfig Configured(string currentVersion, string? feedOverride = null)
    {
        var version = AppVersion.Parse(currentVersion) ?? AppVersion.Parse("0.0.0")!;
        string? feed = feedOverride?.Trim();
        if (string.IsNullOrEmpty(feed)) feed = null;
        return new UpdateConfig
        {
            Channel = UpdateChannel.Stable,
            Repo = "GranthaSangraha/Advaita-GranthaaH",
            FeedBaseUrl = feed,
            CurrentVersion = version,
            UserAgent = $"AdvaitaGranthaaH/{version.Raw}"
        };
    }
}

public sealed class ReleaseAsset
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("browser_download_url")]
    public string? BrowserDownloadUrl { get; set; }

    [JsonPropertyName("size")]
    public long? Size { get; set; }

    public string? Url => BrowserDownloadUrl;
}

public sealed class GitHubRelease
{
    [JsonPropertyName("tag_name")]
    public string TagName { get; set; } = "";

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("html_url")]
    public string? HtmlUrl { get; set; }

    [JsonPropertyName("prerelease")]
    public bool Prerelease { get; set; }

    [JsonPropertyName("draft")]
    public bool Draft { get; set; }

    [JsonPropertyName("assets")]
    public List<ReleaseAsset> Assets { get; set; } = [];
}

/// <summary>Parser for `SHA256SUMS.txt` (sha256sum format).</summary>
public static class ChecksumFile
{
    /// <summary>Maps filename -> lowercase hex digest.</summary>
    public static Dictionary<string, string> Parse(string text)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string rawLine in text.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            var parts = line.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            // Fall back for tab-separated sums, as sha256sum may emit them.
            if (parts.Length < 2)
            {
                parts = line.Split('\t', 2, StringSplitOptions.RemoveEmptyEntries);
            }
            if (parts.Length < 2) continue;

            string digest = parts[0].ToLowerInvariant();
            if (digest.Length != 64 || !digest.All(Uri.IsHexDigit)) continue;

            string name = parts[1].Trim();
            if (name.StartsWith('*')) name = name[1..];
            if (name.Length == 0) continue;
            result[name] = digest;
        }
        return result;
    }

    public static string? DigestFor(string filename, string text) =>
        Parse(text).TryGetValue(filename, out string? digest) ? digest : null;
}
