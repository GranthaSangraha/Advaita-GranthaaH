using AdvaitaGranthaaH.Core;
using Xunit;

namespace AdvaitaGranthaaH.Tests;

public sealed class CoreTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _userDbPath;
    private readonly string _corpusPath;

    public CoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "advaita_tests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _userDbPath = Path.Combine(_tempDir, "user_data.sqlite");

        // Locate resources/corpus.sqlite from test bin directory
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        string? found = null;
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "resources", "corpus.sqlite");
            if (File.Exists(candidate))
            {
                found = candidate;
                break;
            }
            dir = dir.Parent;
        }
        _corpusPath = found ?? throw new FileNotFoundException("Could not locate resources/corpus.sqlite");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, recursive: true); } catch { }
        }
    }

    [Fact]
    public void CatalogAndBrahmaSutraNavigationWork()
    {
        using var db = new AppDatabase(_corpusPath, _userDbPath);
        Assert.True(db.IsCorpusOpen);

        var state = new AppState(db);
        Assert.Equal(40, state.Catalog.Count);

        state.OpenBook("vishnu_sahasranama");
        Assert.NotNull(state.ActiveBook);
        Assert.Equal(3, state.Chapters.Count);
        Assert.True(state.Entries.Count > 0);

        state.OpenBook("brahmasutra");
        Assert.NotNull(state.ActiveBook);
        Assert.Equal(4, state.Chapters.Count);
        Assert.True(state.Padas.Count >= 4);
        Assert.True(state.Entries.Count > 0);
        Assert.True(state.ActiveBook!.TeekaOptions.Count >= 2);
    }

    [Fact]
    public void SearchCorpusFindsDevanagariWithMatras()
    {
        using var db = new AppDatabase(_corpusPath, _userDbPath);
        var (_, hits) = db.SearchCorpus("ब्रह्मजिज्ञासा", "brahmasutra", 10);
        Assert.NotEmpty(hits);
        Assert.All(hits, h => Assert.Contains("ब्रह्मजिज्ञासा", h.SnippetText, StringComparison.Ordinal));

        var (_, vsHits) = db.SearchCorpus("विष्णुर्वषट्कारो", "vishnu_sahasranama", 10);
        Assert.NotEmpty(vsHits);
    }

    [Fact]
    public void SearchIsSubstringAndPerOccurrence()
    {
        using var db = new AppDatabase(_corpusPath, _userDbPath);
        // Inside a longer word: the FTS prefix search missed this.
        var (_, hits) = db.SearchCorpus("परब्रह्म", null, 50);
        Assert.NotEmpty(hits);
        Assert.All(hits, h => Assert.Contains("परब्रह्म", h.SnippetText, StringComparison.Ordinal));
        Assert.All(hits, h => Assert.False(string.IsNullOrEmpty(h.LayerEn)));

        // One hit per occurrence in its layer, numbered in that layer.
        var (_, brahma) = db.SearchCorpus("ब्रह्म", "brahmasutra", 0);
        Assert.NotEmpty(brahma);
        Assert.All(brahma, h => Assert.Contains("ब्रह्म", h.SnippetText, StringComparison.Ordinal));
        // A word sitting three times in one ṭīkā answers three times.
        Assert.Contains(brahma, h => h.MatchIndex >= 2);
    }

    [Fact]
    public void DevaSearchMatchesCodeUnits()
    {
        // `ब्रह्म` inside `ब्रह्मो`: a grapheme search cannot find it.
        var ranges = DevaSearch.Ranges("अथ ब्रह्मो वदति", "ब्रह्म");
        Assert.Single(ranges);
        Assert.Equal(3, ranges[0].Index);

        // ASCII folds, Devanagari does not need it.
        Assert.Equal(2, DevaSearch.Ranges("aBRAHMAbrahma", "brahma").Count);
    }

    [Fact]
    public void DevaBreakAddsMarksToLongWordsOnly()
    {
        string marked = DevaBreak.Breakable("अथातो धर्मजिज्ञासा ।");
        Assert.Equal("अथातो धर्मजिज्ञासा ।", marked);

        string longWord = "सर्वेषांविद्यानांप्रकाशकंभगवत्पादकृतम्";
        string withMarks = DevaBreak.Breakable(longWord);
        Assert.Contains("\u200B\u00AD", withMarks, StringComparison.Ordinal);
        // And the marks never change the words themselves.
        Assert.Equal(longWord, withMarks.Replace("\u200B\u00AD", ""));
    }

    [Fact]
    public void AppVersionComparesLikeMacOS()
    {
        Assert.True(AppVersion.Parse("1.0.39")! > AppVersion.Parse("1.0.38")!);
        Assert.True(AppVersion.Parse("v1.0.38")! == AppVersion.Parse("1.0.38")!);
        Assert.True(AppVersion.Parse("1.0.38-beta.1")! < AppVersion.Parse("1.0.38")!);
        Assert.True(AppVersion.Parse("1.0.38")! > AppVersion.Parse("1.0.38-temp")!);
        Assert.Null(AppVersion.Parse("not-a-version"));
        Assert.Null(AppVersion.Parse(""));
    }

    [Fact]
    public void UpdateChannelSeparatesTemp()
    {
        Assert.True(UpdateChannel.Stable.IsCompatibleSetup("Advaita.GranthaaH_1.0.39_win-x64-setup.exe"));
        Assert.False(UpdateChannel.Stable.IsCompatibleSetup("Advaita.GranthaaH_1.0.39-temp_win-x64-setup.exe"));
        Assert.True(UpdateChannel.Temp.IsCompatibleSetup("Advaita.GranthaaH_1.0.39-temp_win-x64-setup.exe"));
        Assert.True(UpdateChannel.Stable.IsCompatible("v1.0.39"));
        Assert.False(UpdateChannel.Stable.IsCompatible("v1.0.39-temp"));
    }

    [Fact]
    public void ChecksumFileParses()
    {
        string text = "# sums\n"
            + "ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789  Advaita.GranthaaH_1.0.39_win-x64-setup.exe\n"
            + "not-a-digest  other.txt\n";
        Assert.Equal(
            "abcdef0123456789abcdef0123456789abcdef0123456789abcdef0123456789",
            ChecksumFile.DigestFor("Advaita.GranthaaH_1.0.39_win-x64-setup.exe", text));
        Assert.Null(ChecksumFile.DigestFor("missing.exe", text));
    }

    [Fact]
    public void UpdateInstallerScriptWaitsInstallsAndRelaunches()
    {
        string script = UpdateInstaller.BuildHelperScript(@"C:\tmp\setup\Advaita.GranthaaH_1.0.39_win-x64-setup.exe", @"C:\tmp\install.log");
        Assert.Contains("/VERYSILENT", script);
        Assert.Contains("tasklist", script);
        Assert.Contains(@"Advaita.GranthaaH_1.0.39_win-x64-setup.exe", script);
    }

    [Fact]
    public void UserPrefsBookmarksAndReadingStatePersist()
    {
        using (var db = new AppDatabase(_corpusPath, _userDbPath))
        {
            var state = new AppState(db);
            state.Prefs.ThemeMode = "sepia";
            state.Prefs.SepiaWarmth = 0.75;
            state.Prefs.FontSize = 22;
            state.Prefs.UiScale = 1.2;
            state.Prefs.LineSpacing = 8;
            state.NextTourStep();
            state.SkipTour();
            state.SavePrefs();

            state.OpenBook("gita", 1, 0);
            Assert.NotEmpty(state.Entries);
            bool added = state.ToggleBookmark(state.Entries[0]);
            Assert.True(added);
        }

        using (var db2 = new AppDatabase(_corpusPath, _userDbPath))
        {
            var prefs = db2.GetPrefs();
            Assert.Equal("sepia", prefs.ThemeMode);
            Assert.Equal(0.75, prefs.SepiaWarmth, 2);
            Assert.Equal(22, prefs.FontSize, 2);
            Assert.Equal(1.2, prefs.UiScale, 2);
            Assert.Equal(8, prefs.LineSpacing, 2);
            Assert.True(prefs.TourCompleted);

            var rs = db2.GetReadingState();
            Assert.NotNull(rs);
            Assert.Equal("gita", rs!.BookId);
            Assert.Equal(1, rs.ChapterNumber);

            var bms = db2.GetBookmarks();
            Assert.Single(bms);
        }
    }

    [Fact]
    public void DevaChunkerSplitsLongProse()
    {
        var sentence = "अथातो ब्रह्मजिज्ञासा इति सूत्रस्य व्याख्यानं क्रियते । ";
        var longText = string.Concat(Enumerable.Repeat(sentence, 100)); // > 5000 chars
        var chunks = DevaChunker.ChunkText(longText, 2000);
        Assert.True(chunks.Count >= 3);
        Assert.All(chunks, c => Assert.True(c.Length <= 2000));
    }

    [Fact]
    public void SanskritFormatAndPaletteWork()
    {
        Assert.Equal("१२३०", SanskritFormat.ToDevaNum(1230));
        Assert.Equal("४ अध्यायाः", SanskritFormat.FormatDivisionCount("brahmasutra", "prasthana", 4));
        Assert.Equal("१ स्तोत्रम्", SanskritFormat.FormatDivisionCount("dakshinamurti", "stotra", 1));
        Assert.Equal("३ विभागाः", SanskritFormat.FormatDivisionCount("vishnu_sahasranama", "stotra", 3));

        var dark = AppPaletteSpec.Resolve("system", 0.5, systemIsDark: true);
        Assert.True(dark.IsDark);
        var sepia = AppPaletteSpec.Resolve("sepia", 1.0, systemIsDark: false);
        Assert.False(sepia.IsDark);
    }
}
