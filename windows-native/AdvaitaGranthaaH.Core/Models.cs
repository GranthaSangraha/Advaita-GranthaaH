namespace AdvaitaGranthaaH.Core;

public sealed record TeekaOption(string Id, string NameSa);

public sealed record BookSummary(
    string Id,
    string Collection,
    string TitleSa,
    string TitleEn,
    string AuthorSa,
    string ProseLabelSa,
    IReadOnlyList<TeekaOption> TeekaOptions,
    int ChapterCount
);

public sealed record ChapterSummary(int Number, string TitleSa);

public sealed record TocItem(
    int EntryIndex,
    string EntryId,
    string Heading,
    string SubSection,
    string Adhikarana,
    string MoolaPreview
);

public sealed record EntryRecord(
    int EntryIndex,
    string EntryId,
    string Heading,
    string SubSection,
    string Adhikarana,
    string Moola,
    string Bhashya,
    string Teeka,
    IReadOnlyDictionary<string, string> Teekas
);

public sealed record SearchHit(
    string BookId,
    string BookTitleSa,
    string Collection,
    int ChapterNumber,
    int EntryIndex,
    string EntryId,
    string Heading,
    string SnippetText
);

public sealed record BookmarkItem(
    string BookId,
    string BookTitleSa,
    string Collection,
    int ChapterNumber,
    int EntryIndex,
    string EntryId,
    string Heading,
    string MoolaPreview
);

public sealed record ReadingState(string BookId, int ChapterNumber, int EntryIndex);

/// <summary>Where a book was left: its chapter, how far that is, and the
/// verse's own label ("अध्यायः २ · मन्त्रः १४").</summary>
public sealed class BookProgress
{
    public int Chapter { get; set; } = 1;
    public int Percent { get; set; }
    public string Heading { get; set; } = "";
    /// <summary>The verse itself, so a grantha opens where reading stopped.</summary>
    public string EntryId { get; set; } = "";
}

public sealed class UserPrefs
{
    public string ThemeMode { get; set; } = "system"; // "system", "sepia", "light", "dark"
    public double SepiaWarmth { get; set; } = 0.5;
    public double FontSize { get; set; } = 19.0;
    public double UiScale { get; set; } = 1.0;
    public double LineSpacing { get; set; } = 6.0;
    public bool TourCompleted { get; set; }
    public string UiLanguage { get; set; } = "sa"; // "sa" | "en"
    /// <summary>The page is set in the bundled Noto Serif Devanagari unless
    /// this is off, in which case it is set in the device's own face.</summary>
    public bool GranthaFont { get; set; } = true;
}
