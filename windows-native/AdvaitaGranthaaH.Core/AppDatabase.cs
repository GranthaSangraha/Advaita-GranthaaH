using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace AdvaitaGranthaaH.Core;

public sealed class AppDatabase : IDisposable
{
    private readonly SqliteConnection? _corpusDb;
    private readonly SqliteConnection? _userDb;

    public bool IsCorpusOpen => _corpusDb is not null;

    public AppDatabase(string? corpusPath = null, string? userDbPath = null)
    {
        var resolvedCorpus = corpusPath ?? ResolveCorpusPath();
        if (File.Exists(resolvedCorpus))
        {
            var csb = new SqliteConnectionStringBuilder
            {
                DataSource = resolvedCorpus,
                Mode = SqliteOpenMode.ReadOnly,
                Pooling = false
            };
            _corpusDb = new SqliteConnection(csb.ToString());
            _corpusDb.Open();
            using var pragmaCmd = _corpusDb.CreateCommand();
            pragmaCmd.CommandText = "PRAGMA cache_size = -2000; PRAGMA mmap_size = 0;";
            pragmaCmd.ExecuteNonQuery();
        }

        string resolvedUserPath;
        if (!string.IsNullOrWhiteSpace(userDbPath))
        {
            resolvedUserPath = userDbPath;
            var dir = Path.GetDirectoryName(resolvedUserPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        }
        else
        {
            var portableMarker = Path.Combine(AppContext.BaseDirectory, "portable.marker");
            if (File.Exists(portableMarker) && CanWriteDirectory(AppContext.BaseDirectory))
            {
                resolvedUserPath = Path.Combine(AppContext.BaseDirectory, "user_data.sqlite");
            }
            else
            {
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var appDir = Path.Combine(appData, "AdvaitaGranthaaH");
                Directory.CreateDirectory(appDir);
                resolvedUserPath = Path.Combine(appDir, "user_data.sqlite");
            }
        }

        var userCsb = new SqliteConnectionStringBuilder
        {
            DataSource = resolvedUserPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        };
        _userDb = new SqliteConnection(userCsb.ToString());
        _userDb.Open();

        using (var initCmd = _userDb.CreateCommand())
        {
            initCmd.CommandText = """
                CREATE TABLE IF NOT EXISTS bookmarks (
                    book_id TEXT NOT NULL,
                    collection TEXT NOT NULL DEFAULT '',
                    chapter_number INTEGER NOT NULL,
                    entry_index INTEGER NOT NULL,
                    entry_id TEXT NOT NULL,
                    book_title_sa TEXT NOT NULL,
                    heading TEXT NOT NULL,
                    moola_preview TEXT NOT NULL,
                    created_at TEXT NOT NULL DEFAULT (datetime('now')),
                    PRIMARY KEY (book_id, chapter_number, entry_index)
                );
                CREATE TABLE IF NOT EXISTS reading_state (
                    id INTEGER PRIMARY KEY CHECK (id = 1),
                    book_id TEXT NOT NULL,
                    chapter_number INTEGER NOT NULL,
                    entry_index INTEGER NOT NULL
                );
                CREATE TABLE IF NOT EXISTS book_progress (
                    book_id TEXT PRIMARY KEY,
                    chapter_number INTEGER NOT NULL DEFAULT 1,
                    percent INTEGER NOT NULL DEFAULT 0,
                    heading TEXT NOT NULL DEFAULT '',
                    entry_id TEXT NOT NULL DEFAULT '',
                    updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
                );
                CREATE TABLE IF NOT EXISTS prefs (
                    id INTEGER PRIMARY KEY CHECK (id = 1),
                    theme_mode TEXT NOT NULL DEFAULT 'system',
                    sepia_warmth REAL NOT NULL DEFAULT 0.5,
                    font_size REAL NOT NULL DEFAULT 19.0,
                    line_spacing REAL NOT NULL DEFAULT 6.0,
                    tour_completed INTEGER NOT NULL DEFAULT 0,
                    ui_language TEXT NOT NULL DEFAULT 'sa',
                    grantha_font INTEGER NOT NULL DEFAULT 1,
                    update_auto_check INTEGER NOT NULL DEFAULT 0,
                    update_interval_hours INTEGER NOT NULL DEFAULT 24
                );
                INSERT OR IGNORE INTO prefs(id) VALUES (1);
                """;
            initCmd.ExecuteNonQuery();
        }
        MigrateUserDb();
    }

    private static bool CanWriteDirectory(string dir)
    {
        try
        {
            var probe = Path.Combine(dir, $".write_probe_{Guid.NewGuid():N}.tmp");
            using (File.Create(probe, 1, FileOptions.DeleteOnClose)) { }
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static string ResolveCorpusPath()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "resources", "corpus.sqlite"),
            Path.Combine(AppContext.BaseDirectory, "corpus.sqlite"),
            Path.Combine(Directory.GetCurrentDirectory(), "resources", "corpus.sqlite"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "resources", "corpus.sqlite"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "resources", "corpus.sqlite"),
        };

        foreach (var path in candidates)
        {
            if (File.Exists(path)) return Path.GetFullPath(path);
        }

        return Path.Combine(AppContext.BaseDirectory, "resources", "corpus.sqlite");
    }

    private void MigrateUserDb()
    {
        EnsureColumn("prefs", "line_spacing", "REAL NOT NULL DEFAULT 6.0");
        EnsureColumn("prefs", "ui_scale", "REAL NOT NULL DEFAULT 1.0");
        EnsureColumn("prefs", "tour_completed", "INTEGER NOT NULL DEFAULT 0");
        EnsureColumn("prefs", "ui_language", "TEXT NOT NULL DEFAULT 'sa'");
        EnsureColumn("prefs", "grantha_font", "INTEGER NOT NULL DEFAULT 1");
        EnsureColumn("book_progress", "heading", "TEXT NOT NULL DEFAULT ''");
        EnsureColumn("book_progress", "entry_id", "TEXT NOT NULL DEFAULT ''");
        EnsureColumn("bookmarks", "collection", "TEXT NOT NULL DEFAULT ''");
        EnsureColumn("prefs", "update_auto_check", "INTEGER NOT NULL DEFAULT 0");
        EnsureColumn("prefs", "update_interval_hours", "INTEGER NOT NULL DEFAULT 24");
        EnsureColumn("prefs", "update_last_check_at", "REAL");
        EnsureColumn("prefs", "update_skipped_version", "TEXT");
        EnsureColumn("prefs", "update_feed_base_url", "TEXT");
    }

    private void EnsureColumn(string table, string column, string definition)
    {
        if (_userDb is null) return;
        bool exists = false;
        using (var cmd = _userDb.CreateCommand())
        {
            cmd.CommandText = $"PRAGMA table_info({table})";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                if (!reader.IsDBNull(1) && reader.GetString(1) == column)
                {
                    exists = true;
                    break;
                }
            }
        }
        if (!exists)
        {
            using var alter = _userDb.CreateCommand();
            alter.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {definition}";
            alter.ExecuteNonQuery();
        }
    }

    public UserPrefs GetPrefs()
    {
        var prefs = new UserPrefs();
        if (_userDb is null) return prefs;

        using var cmd = _userDb.CreateCommand();
        cmd.CommandText = "SELECT theme_mode, sepia_warmth, font_size, line_spacing, tour_completed, ui_language, grantha_font, ui_scale, update_auto_check, update_interval_hours, update_last_check_at, update_skipped_version, update_feed_base_url FROM prefs WHERE id = 1";
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            prefs.ThemeMode = reader.IsDBNull(0) ? "system" : reader.GetString(0);
            prefs.SepiaWarmth = reader.IsDBNull(1) ? 0.5 : reader.GetDouble(1);
            prefs.FontSize = reader.IsDBNull(2) ? 19.0 : reader.GetDouble(2);
            prefs.LineSpacing = reader.IsDBNull(3) ? 6.0 : reader.GetDouble(3);
            prefs.TourCompleted = !reader.IsDBNull(4) && reader.GetInt32(4) != 0;
            prefs.UiLanguage = !reader.IsDBNull(5) && reader.GetString(5) == "en" ? "en" : "sa";
            prefs.GranthaFont = reader.IsDBNull(6) || reader.GetInt32(6) != 0;
            prefs.UiScale = reader.IsDBNull(7) ? 1.0 : Math.Clamp(reader.GetDouble(7), 0.8, 1.4);
            prefs.UpdateAutoCheck = !reader.IsDBNull(8) && reader.GetInt32(8) != 0;
            int interval = reader.IsDBNull(9) ? 24 : reader.GetInt32(9);
            prefs.UpdateIntervalHours = interval is 24 or 168 or 0 ? interval : 24;
            prefs.UpdateLastCheckAtUnix = reader.IsDBNull(10) ? null : reader.GetDouble(10);
            prefs.UpdateSkippedVersion = reader.IsDBNull(11) ? null : reader.GetString(11);
            prefs.UpdateFeedBaseUrl = reader.IsDBNull(12) ? null : reader.GetString(12);
        }
        return prefs;
    }

    /// <summary>How far every book has been read: the chapter it was left at
    /// and its whole percentage. A book with no row was never opened.</summary>
    public Dictionary<string, BookProgress> GetBookProgress()
    {
        var map = new Dictionary<string, BookProgress>();
        if (_userDb is null) return map;
        using var cmd = _userDb.CreateCommand();
        cmd.CommandText = "SELECT book_id, chapter_number, percent, heading, entry_id FROM book_progress";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            if (reader.IsDBNull(0)) continue;
            map[reader.GetString(0)] = new BookProgress
            {
                Chapter = reader.IsDBNull(1) ? 1 : reader.GetInt32(1),
                Percent = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                Heading = reader.IsDBNull(3) ? "" : reader.GetString(3),
                EntryId = reader.IsDBNull(4) ? "" : reader.GetString(4)
            };
        }
        return map;
    }

    public void SaveBookProgress(string bookId, int chapter, int percent, string heading, string entryId)
    {
        if (_userDb is null) return;
        using var cmd = _userDb.CreateCommand();
        cmd.CommandText = """
            INSERT INTO book_progress (book_id, chapter_number, percent, heading, entry_id, updated_at)
            VALUES ($id, $chapter, $percent, $heading, $entry, CURRENT_TIMESTAMP)
            ON CONFLICT(book_id) DO UPDATE SET
                chapter_number = excluded.chapter_number,
                percent = excluded.percent,
                heading = excluded.heading,
                entry_id = excluded.entry_id,
                updated_at = CURRENT_TIMESTAMP
            """;
        cmd.Parameters.AddWithValue("$id", bookId);
        cmd.Parameters.AddWithValue("$chapter", chapter);
        cmd.Parameters.AddWithValue("$percent", Math.Clamp(percent, 0, 100));
        cmd.Parameters.AddWithValue("$heading", heading ?? "");
        cmd.Parameters.AddWithValue("$entry", entryId ?? "");
        cmd.ExecuteNonQuery();
    }

    public void SavePrefs(UserPrefs p)
    {
        if (_userDb is null) return;
        using var cmd = _userDb.CreateCommand();
        cmd.CommandText = """
            INSERT INTO prefs (id, theme_mode, sepia_warmth, font_size, line_spacing, tour_completed, ui_language, grantha_font, ui_scale, update_auto_check, update_interval_hours, update_last_check_at, update_skipped_version, update_feed_base_url)
            VALUES (1, $theme, $warmth, $font, $line, $tour, $lang, $grantha, $scale, $updAuto, $updInterval, $updLast, $updSkip, $updFeed)
            ON CONFLICT(id) DO UPDATE SET
                theme_mode = excluded.theme_mode,
                sepia_warmth = excluded.sepia_warmth,
                font_size = excluded.font_size,
                line_spacing = excluded.line_spacing,
                tour_completed = excluded.tour_completed,
                ui_language = excluded.ui_language,
                grantha_font = excluded.grantha_font,
                ui_scale = excluded.ui_scale,
                update_auto_check = excluded.update_auto_check,
                update_interval_hours = excluded.update_interval_hours,
                update_last_check_at = excluded.update_last_check_at,
                update_skipped_version = excluded.update_skipped_version,
                update_feed_base_url = excluded.update_feed_base_url
            """;
        cmd.Parameters.AddWithValue("$theme", p.ThemeMode);
        cmd.Parameters.AddWithValue("$warmth", p.SepiaWarmth);
        cmd.Parameters.AddWithValue("$font", p.FontSize);
        cmd.Parameters.AddWithValue("$line", p.LineSpacing);
        cmd.Parameters.AddWithValue("$tour", p.TourCompleted ? 1 : 0);
        cmd.Parameters.AddWithValue("$lang", p.UiLanguage == "en" ? "en" : "sa");
        cmd.Parameters.AddWithValue("$grantha", p.GranthaFont ? 1 : 0);
        cmd.Parameters.AddWithValue("$scale", Math.Clamp(p.UiScale, 0.8, 1.4));
        cmd.Parameters.AddWithValue("$updAuto", p.UpdateAutoCheck ? 1 : 0);
        cmd.Parameters.AddWithValue("$updInterval", p.UpdateIntervalHours is 24 or 168 or 0 ? p.UpdateIntervalHours : 24);
        cmd.Parameters.AddWithValue("$updLast", (object?)p.UpdateLastCheckAtUnix ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$updSkip", (object?)p.UpdateSkippedVersion ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$updFeed", (object?)p.UpdateFeedBaseUrl ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public IReadOnlyList<BookSummary> GetCatalog()
    {
        var books = new List<BookSummary>();
        if (_corpusDb is null) return books;

        using var cmd = _corpusDb.CreateCommand();
        cmd.CommandText = "SELECT id, collection, title_sa, title_en, author_sa, prose_label_sa, teeka_options_json, chapter_count FROM books ORDER BY sort_order ASC, title_en ASC";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var teekaJson = reader.IsDBNull(6) ? "[]" : reader.GetString(6);
            var opts = ParseTeekaOptions(teekaJson);
            books.Add(new BookSummary(
                Id: reader.GetString(0),
                Collection: reader.GetString(1),
                TitleSa: reader.GetString(2),
                TitleEn: reader.IsDBNull(3) ? "" : reader.GetString(3),
                AuthorSa: reader.IsDBNull(4) ? "" : reader.GetString(4),
                ProseLabelSa: reader.IsDBNull(5) ? "" : reader.GetString(5),
                TeekaOptions: opts,
                ChapterCount: reader.GetInt32(7)
            ));
        }
        return books;
    }

    private static IReadOnlyList<TeekaOption> ParseTeekaOptions(string json)
    {
        var list = new List<TeekaOption>();
        if (string.IsNullOrWhiteSpace(json)) return list;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return list;
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                if (el.TryGetProperty("id", out var idProp) && el.TryGetProperty("nameSa", out var nameProp))
                {
                    var id = idProp.GetString();
                    var name = nameProp.GetString();
                    if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(name))
                    {
                        list.Add(new TeekaOption(id, name));
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Ignore malformed metadata
        }
        return list;
    }

    public IReadOnlyList<ChapterSummary> GetChapters(string bookId)
    {
        var chapters = new List<ChapterSummary>();
        if (_corpusDb is null) return chapters;

        using var cmd = _corpusDb.CreateCommand();
        cmd.CommandText = "SELECT number, title_sa FROM chapters WHERE book_id = $bid ORDER BY number ASC";
        cmd.Parameters.AddWithValue("$bid", bookId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            chapters.Add(new ChapterSummary(reader.GetInt32(0), reader.GetString(1)));
        }
        return chapters;
    }

    public IReadOnlyList<TocItem> GetChapterToc(string bookId, int chapterNumber)
    {
        var items = new List<TocItem>();
        if (_corpusDb is null) return items;

        using var cmd = _corpusDb.CreateCommand();
        cmd.CommandText = "SELECT entry_index, entry_id, heading, sub_section, adhikarana, substr(moola, 1, 80) FROM entries WHERE book_id = $bid AND chapter_number = $ch ORDER BY entry_index ASC";
        cmd.Parameters.AddWithValue("$bid", bookId);
        cmd.Parameters.AddWithValue("$ch", chapterNumber);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var preview = reader.IsDBNull(5) ? "" : reader.GetString(5).Replace('\n', ' ');
            items.Add(new TocItem(
                EntryIndex: reader.GetInt32(0),
                EntryId: reader.GetString(1),
                Heading: reader.IsDBNull(2) ? "" : reader.GetString(2),
                SubSection: reader.IsDBNull(3) ? "" : reader.GetString(3),
                Adhikarana: reader.IsDBNull(4) ? "" : reader.GetString(4),
                MoolaPreview: preview
            ));
        }
        return items;
    }

    public IReadOnlyList<EntryRecord> GetChapterEntries(string bookId, int chapterNumber)
    {
        var entries = new List<EntryRecord>();
        if (_corpusDb is null) return entries;

        using var cmd = _corpusDb.CreateCommand();
        cmd.CommandText = "SELECT entry_index, entry_id, heading, sub_section, adhikarana, moola, bhashya, teeka, teekas_json FROM entries WHERE book_id = $bid AND chapter_number = $ch ORDER BY entry_index ASC";
        cmd.Parameters.AddWithValue("$bid", bookId);
        cmd.Parameters.AddWithValue("$ch", chapterNumber);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var teekasJson = reader.IsDBNull(8) ? "{}" : reader.GetString(8);
            var teekasMap = ParseTeekasMap(teekasJson);
            entries.Add(new EntryRecord(
                EntryIndex: reader.GetInt32(0),
                EntryId: reader.GetString(1),
                Heading: reader.IsDBNull(2) ? "" : reader.GetString(2),
                SubSection: reader.IsDBNull(3) ? "" : reader.GetString(3),
                Adhikarana: reader.IsDBNull(4) ? "" : reader.GetString(4),
                Moola: reader.IsDBNull(5) ? "" : reader.GetString(5),
                Bhashya: reader.IsDBNull(6) ? "" : reader.GetString(6),
                Teeka: reader.IsDBNull(7) ? "" : reader.GetString(7),
                Teekas: teekasMap
            ));
        }
        return entries;
    }

    private static IReadOnlyDictionary<string, string> ParseTeekasMap(string json)
    {
        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(json)) return dict;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return dict;
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.String)
                {
                    dict[prop.Name] = prop.Value.GetString() ?? "";
                }
            }
        }
        catch (JsonException)
        {
            // Ignore malformed JSON
        }
        return dict;
    }

    /// <summary>
    /// Every place the query occurs, in this grantha or in all of them.
    /// Substring matching, because the FTS tokenizer would only find a word
    /// that starts with the query and miss `परब्रह्म`; macOS and Android match
    /// substrings, and the three readers must answer with the same number.
    /// One hit per occurrence, carrying its layer and its number in that
    /// layer, so opening a result can land on the very piece that holds it.
    /// </summary>
    public (double ElapsedMs, IReadOnlyList<SearchHit> Hits) SearchCorpus(string rawQuery, string? bookIdFilter = null, int limit = 0)
    {
        var sw = Stopwatch.StartNew();
        var query = rawQuery.Trim();
        if (string.IsNullOrEmpty(query) || _corpusDb is null)
        {
            return (0, []);
        }

        var hits = new List<SearchHit>();
        using var cmd = _corpusDb.CreateCommand();
        cmd.CommandText = bookIdFilter is null ? """
            SELECT f.book_id, b.title_sa, b.collection, f.chapter_number, f.entry_index, f.entry_id, f.heading,
                   f.moola, f.bhashya, f.teeka, f.teekas_json, b.teeka_options_json
            FROM entries f
            JOIN books b ON b.id = f.book_id
            WHERE (f.moola LIKE $pat OR f.bhashya LIKE $pat OR f.teeka LIKE $pat OR f.teekas_json LIKE $pat
                   OR f.heading LIKE $pat OR f.adhikarana LIKE $pat)
            ORDER BY b.sort_order ASC, f.chapter_number ASC, f.entry_index ASC
            """ : """
            SELECT f.book_id, b.title_sa, b.collection, f.chapter_number, f.entry_index, f.entry_id, f.heading,
                   f.moola, f.bhashya, f.teeka, f.teekas_json, b.teeka_options_json
            FROM entries f
            JOIN books b ON b.id = f.book_id
            WHERE (f.moola LIKE $pat OR f.bhashya LIKE $pat OR f.teeka LIKE $pat OR f.teekas_json LIKE $pat
                   OR f.heading LIKE $pat OR f.adhikarana LIKE $pat)
              AND f.book_id = $bid
            ORDER BY b.sort_order ASC, f.chapter_number ASC, f.entry_index ASC
            """;
        cmd.Parameters.AddWithValue("$pat", "%" + query + "%");
        if (bookIdFilter is not null) cmd.Parameters.AddWithValue("$bid", bookIdFilter);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            string bookId = reader.GetString(0);
            string bookTitleSa = reader.GetString(1);
            string collection = reader.GetString(2);
            int chapterNumber = reader.GetInt32(3);
            int entryIndex = reader.GetInt32(4);
            string entryId = reader.GetString(5);
            string heading = reader.IsDBNull(6) ? "" : reader.GetString(6);
            string moola = reader.IsDBNull(7) ? "" : reader.GetString(7);
            string bhashya = reader.IsDBNull(8) ? "" : reader.GetString(8);
            string teeka = reader.IsDBNull(9) ? "" : reader.GetString(9);
            string teekasJson = reader.IsDBNull(10) ? "{}" : reader.GetString(10);
            var teekaOptions = ParseTeekaOptions(reader.IsDBNull(11) ? "[]" : reader.GetString(11));

            void Expand(string layerSa, string layerEn, string text, string layerId = "")
            {
                if (string.IsNullOrEmpty(text)) return;
                // Code unit by code unit, as macOS and Android do: a canonical-
                // equivalence comparison misses `ब्रह्मे` inside `ब्रह्मो`.
                var ranges = DevaSearch.Ranges(text, query);
                for (int matchIndex = 0; matchIndex < ranges.Count; matchIndex++)
                {
                    var (index, length) = ranges[matchIndex];
                    hits.Add(new SearchHit(
                        BookId: bookId,
                        BookTitleSa: bookTitleSa,
                        Collection: collection,
                        ChapterNumber: chapterNumber,
                        EntryIndex: entryIndex,
                        EntryId: entryId,
                        Heading: heading,
                        SnippetText: Snippet(text, index, length),
                        LayerEn: layerEn,
                        LayerSa: layerSa,
                        LayerId: layerId,
                        MatchIndex: matchIndex));
                    if (limit > 0 && hits.Count >= limit) return;
                }
            }

            Expand("मूलम्", "Moola", moola);
            Expand("भाष्यम्", "Bhashya", bhashya);
            var teekas = ParseTeekasMap(teekasJson);
            if (teekas.Count > 0)
            {
                var names = teekaOptions.ToDictionary(o => o.Id, o => o.NameSa);
                foreach (var (id, text) in teekas.OrderBy(kv => kv.Key, StringComparer.Ordinal))
                {
                    Expand(names.TryGetValue(id, out var name) ? name : "टीका", "Teeka", text, id);
                    if (limit > 0 && hits.Count >= limit) break;
                }
            }
            else
            {
                Expand("टीका", "Teeka", teeka);
            }

            if (limit > 0 && hits.Count >= limit) break;
        }

        sw.Stop();
        return (sw.Elapsed.TotalMilliseconds, hits);
    }

    /// <summary>The words around one occurrence, with the line breaks of the
    /// page flattened — so a verse's pāda breaks never crowd the snippet.</summary>
    private static string Snippet(string text, int index, int length, int radius = 60)
    {
        int start = Math.Max(0, index - radius);
        int end = Math.Min(text.Length, index + length + radius);
        string body = text.Substring(start, end - start).Replace('\n', ' ').Replace("  ", " ");
        return (start > 0 ? "…" : "") + body + (end < text.Length ? "…" : "");
    }

    /// <summary>Kept for callers that still build an FTS query; the corpus
    /// search itself is substring-based now (see <see cref="SearchCorpus"/>).</summary>
    public static string BuildFtsQuery(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var tokens = raw.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var parts = new List<string>();
        foreach (var tok in tokens)
        {
            var sb = new StringBuilder();
            foreach (char ch in tok)
            {
                if (char.IsLetterOrDigit(ch) || (ch >= '\u0900' && ch <= '\u097F'))
                {
                    sb.Append(ch);
                }
            }
            if (sb.Length > 0)
            {
                parts.Add($"\"{sb}\"*");
            }
        }
        return string.Join(" AND ", parts);
    }

    public IReadOnlyList<BookmarkItem> GetBookmarks()
    {
        var list = new List<BookmarkItem>();
        if (_userDb is null) return list;

        using var cmd = _userDb.CreateCommand();
        cmd.CommandText = "SELECT book_id, book_title_sa, collection, chapter_number, entry_index, entry_id, heading, moola_preview FROM bookmarks ORDER BY created_at DESC";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new BookmarkItem(
                BookId: reader.GetString(0),
                BookTitleSa: reader.GetString(1),
                Collection: reader.IsDBNull(2) ? "" : reader.GetString(2),
                ChapterNumber: reader.GetInt32(3),
                EntryIndex: reader.GetInt32(4),
                EntryId: reader.GetString(5),
                Heading: reader.GetString(6),
                MoolaPreview: reader.GetString(7)
            ));
        }
        return list;
    }

    public bool ToggleBookmark(BookmarkItem item)
    {
        if (_userDb is null) return false;

        bool exists = false;
        using (var check = _userDb.CreateCommand())
        {
            check.CommandText = "SELECT EXISTS(SELECT 1 FROM bookmarks WHERE book_id = $bid AND chapter_number = $ch AND entry_index = $idx)";
            check.Parameters.AddWithValue("$bid", item.BookId);
            check.Parameters.AddWithValue("$ch", item.ChapterNumber);
            check.Parameters.AddWithValue("$idx", item.EntryIndex);
            var res = check.ExecuteScalar();
            exists = res is long l && l != 0;
        }

        if (exists)
        {
            using var del = _userDb.CreateCommand();
            del.CommandText = "DELETE FROM bookmarks WHERE book_id = $bid AND chapter_number = $ch AND entry_index = $idx";
            del.Parameters.AddWithValue("$bid", item.BookId);
            del.Parameters.AddWithValue("$ch", item.ChapterNumber);
            del.Parameters.AddWithValue("$idx", item.EntryIndex);
            del.ExecuteNonQuery();
            return false;
        }
        else
        {
            using var ins = _userDb.CreateCommand();
            ins.CommandText = """
                INSERT INTO bookmarks (book_id, book_title_sa, collection, chapter_number, entry_index, entry_id, heading, moola_preview)
                VALUES ($bid, $title, $col, $ch, $idx, $eid, $head, $prev)
                """;
            ins.Parameters.AddWithValue("$bid", item.BookId);
            ins.Parameters.AddWithValue("$title", item.BookTitleSa);
            ins.Parameters.AddWithValue("$col", item.Collection);
            ins.Parameters.AddWithValue("$ch", item.ChapterNumber);
            ins.Parameters.AddWithValue("$idx", item.EntryIndex);
            ins.Parameters.AddWithValue("$eid", item.EntryId);
            ins.Parameters.AddWithValue("$head", item.Heading);
            ins.Parameters.AddWithValue("$prev", item.MoolaPreview);
            ins.ExecuteNonQuery();
            return true;
        }
    }

    public ReadingState? GetReadingState()
    {
        if (_userDb is null) return null;
        using var cmd = _userDb.CreateCommand();
        cmd.CommandText = "SELECT book_id, chapter_number, entry_index FROM reading_state WHERE id = 1";
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            return new ReadingState(reader.GetString(0), reader.GetInt32(1), reader.GetInt32(2));
        }
        return null;
    }

    public void SaveReadingState(ReadingState rs)
    {
        if (_userDb is null) return;
        using var cmd = _userDb.CreateCommand();
        cmd.CommandText = """
            INSERT INTO reading_state (id, book_id, chapter_number, entry_index)
            VALUES (1, $bid, $ch, $idx)
            ON CONFLICT(id) DO UPDATE SET
                book_id = excluded.book_id,
                chapter_number = excluded.chapter_number,
                entry_index = excluded.entry_index
            """;
        cmd.Parameters.AddWithValue("$bid", rs.BookId);
        cmd.Parameters.AddWithValue("$ch", rs.ChapterNumber);
        cmd.Parameters.AddWithValue("$idx", rs.EntryIndex);
        cmd.ExecuteNonQuery();
    }

    public void Dispose()
    {
        _corpusDb?.Dispose();
        _userDb?.Dispose();
    }
}
