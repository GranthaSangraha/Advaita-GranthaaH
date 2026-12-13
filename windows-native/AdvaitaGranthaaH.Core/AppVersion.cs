namespace AdvaitaGranthaaH.Core;

/// <summary>
/// A tolerant semantic version used for update comparisons.
///
/// Accepts `1.0.36`, `v1.0.36`, `1.0.36-temp`, `1.0.36-beta.1`, etc.
/// Only the numeric core is compared numerically; a pre-release suffix makes
/// a version sort *below* the same core without a suffix (semver behaviour).
/// This is the same rule the macOS updater compares with.
/// </summary>
public sealed class AppVersion : IComparable<AppVersion>, IEquatable<AppVersion>
{
    public int Major { get; }
    public int Minor { get; }
    public int Patch { get; }
    public string? Prerelease { get; }
    public string Raw { get; }

    private AppVersion(int major, int minor, int patch, string? prerelease, string raw)
    {
        Major = major;
        Minor = minor;
        Patch = patch;
        Prerelease = prerelease;
        Raw = raw;
    }

    public static AppVersion? Parse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var value = input.Trim();
        if (value.StartsWith('v') || value.StartsWith('V')) value = value[1..];
        if (value.Length == 0) return null;

        string core = value;
        string? prerelease = null;
        int dash = value.IndexOf('-');
        if (dash >= 0)
        {
            core = value[..dash];
            prerelease = value[(dash + 1)..];
            if (prerelease.Length == 0) prerelease = null;
        }

        var numbers = core.Split('.', StringSplitOptions.None);
        if (numbers.Length is < 1 or > 3) return null;

        var parsed = new List<int>(3);
        foreach (var number in numbers)
        {
            if (!int.TryParse(number, out int n) || n < 0) return null;
            parsed.Add(n);
        }
        while (parsed.Count < 3) parsed.Add(0);

        return new AppVersion(parsed[0], parsed[1], parsed[2], prerelease, value);
    }

    public bool IsPrerelease => Prerelease is not null;

    public int CompareTo(AppVersion? other)
    {
        if (other is null) return 1;
        if (Major != other.Major) return Major.CompareTo(other.Major);
        if (Minor != other.Minor) return Minor.CompareTo(other.Minor);
        if (Patch != other.Patch) return Patch.CompareTo(other.Patch);
        return (Prerelease, other.Prerelease) switch
        {
            (null, null) => 0,
            (null, _) => 1,
            (_, null) => -1,
            (var left, var right) => NaturalCompare(left!, right!)
        };
    }

    /// <summary>Numeric-aware comparison, as macOS's `.numeric` option does.</summary>
    private static int NaturalCompare(string left, string right)
    {
        int i = 0, j = 0;
        while (i < left.Length && j < right.Length)
        {
            if (char.IsDigit(left[i]) && char.IsDigit(right[j]))
            {
                int iEnd = i;
                while (iEnd < left.Length && char.IsDigit(left[iEnd])) iEnd++;
                int jEnd = j;
                while (jEnd < right.Length && char.IsDigit(right[jEnd])) jEnd++;
                string leftNum = left[i..iEnd].TrimStart('0');
                string rightNum = right[j..jEnd].TrimStart('0');
                if (leftNum.Length != rightNum.Length)
                {
                    return leftNum.Length.CompareTo(rightNum.Length);
                }
                int byValue = string.CompareOrdinal(leftNum, rightNum);
                if (byValue != 0) return byValue;
                i = iEnd;
                j = jEnd;
            }
            else
            {
                int byLetter = left[i].CompareTo(right[j]);
                if (byLetter != 0) return byLetter;
                i++;
                j++;
            }
        }
        return (left.Length - i).CompareTo(right.Length - j);
    }

    public bool Equals(AppVersion? other) => CompareTo(other) == 0 && Raw == other?.Raw;

    public override bool Equals(object? obj) => Equals(obj as AppVersion);

    public override int GetHashCode() => HashCode.Combine(Major, Minor, Patch, Prerelease);

    public override string ToString() => Raw;

    public static bool operator >(AppVersion left, AppVersion right) => left.CompareTo(right) > 0;
    public static bool operator <(AppVersion left, AppVersion right) => left.CompareTo(right) < 0;
    public static bool operator >=(AppVersion left, AppVersion right) => left.CompareTo(right) >= 0;
    public static bool operator <=(AppVersion left, AppVersion right) => left.CompareTo(right) <= 0;
    public static bool operator ==(AppVersion? left, AppVersion? right) =>
        left is null ? right is null : left.Equals(right);
    public static bool operator !=(AppVersion? left, AppVersion? right) => !(left == right);
}
