package com.advaitagranthaah.reader.data

import android.content.Context
import com.advaitagranthaah.reader.model.BookmarkItem
import com.advaitagranthaah.reader.model.CatalogItem
import com.advaitagranthaah.reader.model.Chapter
import com.advaitagranthaah.reader.model.GlobalSearchHit
import com.advaitagranthaah.reader.model.ReadingTheme
import com.advaitagranthaah.reader.model.ScriptureBook
import com.advaitagranthaah.reader.model.TeekaOption
import com.advaitagranthaah.reader.model.VerseEntry
import com.advaitagranthaah.reader.ui.searchable
import com.advaitagranthaah.reader.ui.verseMatches
import org.json.JSONArray
import org.json.JSONObject
import java.util.concurrent.ConcurrentHashMap

/** Screen orientation lock used while a book is open. */
enum class OrientationLock(val code: String) {
    AUTO("auto"),
    PORTRAIT("portrait"),
    LANDSCAPE("landscape");

    companion object {
        fun fromCode(code: String?): OrientationLock =
            entries.firstOrNull { it.code == code } ?: AUTO
    }
}

const val DEFAULT_UI_SCALE = 1f
const val DEFAULT_SEPIA_WARMTH = 0.15f
const val DEFAULT_FONT_SIZE = 18f
const val DEFAULT_LINE_SPACING = 1.55f

/// The most rows one grantha may put in the whole-grantha answer: a word like
/// *brahma* matches thousands of verses in one grantha alone, and every row
/// holds the whole verse it was found in, so an unbounded answer ran to tens of
/// thousands of verses and was killed for memory.
const val SEARCH_ROWS_PER_BOOK = 20

/** Where a book was left: its chapter, how far that is, and the verse's label. */
data class BookProgress(
    val chapter: Int,
    val percent: Int,
    val heading: String,
    val entryId: String
)

data class LastReadPosition(
    val bookId: String,
    val chapterNumber: Int,
    val entryId: String?
)

class OfflineRepository(private val context: Context) {

    private val prefs = context.getSharedPreferences("prasthana_prefs", Context.MODE_PRIVATE)
    private val assetDir = "advaita_granthaah"
    private val bookCache = ConcurrentHashMap<String, ScriptureBook>()

    fun loadCatalog(): List<CatalogItem> {
        return try {
            val jsonStr = context.assets.open("$assetDir/catalog.json")
                .bufferedReader().use { it.readText() }
            val arr = JSONArray(jsonStr)
            List(arr.length()) { i ->
                val obj = arr.getJSONObject(i)
                val teekaArr = obj.optJSONArray("teekaNames")
                val teekaList = if (teekaArr != null) {
                    List(teekaArr.length()) { tIdx -> teekaArr.optString(tIdx) }.filter { it.isNotBlank() }
                } else emptyList()
                CatalogItem(
                    id = obj.optString("id"),
                    collection = obj.optString("collection", "prasthana"),
                    category = obj.optString("category"),
                    titleSa = obj.optString("titleSa"),
                    titleEn = obj.optString("titleEn"),
                    authorSa = obj.optString("authorSa"),
                    teekaNameSa = obj.optString("teekaNameSa"),
                    teekaNames = teekaList,
                    chapterCount = obj.optInt("chapterCount", 1),
                    file = obj.optString("file"),
                    chapterUnitSa = obj.optString("chapterUnitSa", ""),
                    chapterUnitPluralSa = obj.optString("chapterUnitPluralSa", "")
                )
            }
        } catch (e: Exception) {
            emptyList()
        }
    }

    fun loadBook(fileName: String): ScriptureBook? {
        bookCache[fileName]?.let { return it }
        return try {
            val jsonStr = context.assets.open("$assetDir/$fileName")
                .bufferedReader().use { it.readText() }
            val obj = JSONObject(jsonStr)

            val teekaOptionsArr = obj.optJSONArray("teekaOptions")
            val teekaOptions = if (teekaOptionsArr != null) {
                List(teekaOptionsArr.length()) { idx ->
                    val tObj = teekaOptionsArr.getJSONObject(idx)
                    TeekaOption(
                        id = tObj.optString("id"),
                        nameSa = tObj.optString("nameSa")
                    )
                }
            } else {
                val fallbackName = obj.optString("teekaNameSa")
                if (fallbackName.isNotBlank()) listOf(TeekaOption(id = "default", nameSa = fallbackName))
                else emptyList()
            }

            val chaptersArr = obj.optJSONArray("chapters") ?: JSONArray()
            val chapters = List(chaptersArr.length()) { cIdx ->
                val cObj = chaptersArr.getJSONObject(cIdx)
                val entriesArr = cObj.optJSONArray("entries") ?: JSONArray()
                val entries = List(entriesArr.length()) { eIdx ->
                    val eObj = entriesArr.getJSONObject(eIdx)
                    val teekaFallback = eObj.optString("teeka")
                    val teekasObj = eObj.optJSONObject("teekas")
                    val teekasMap = buildMap {
                        if (teekasObj != null) {
                            val keys = teekasObj.keys()
                            while (keys.hasNext()) {
                                val k = keys.next()
                                val v = teekasObj.optString(k)
                                if (v.isNotBlank()) put(k, v)
                            }
                        } else if (teekaFallback.isNotBlank()) {
                            put(teekaOptions.first().id, teekaFallback)
                        }
                    }
                    VerseEntry(
                        id = eObj.optString("id"),
                        heading = eObj.optString("heading"),
                        subSection = eObj.optString("subSection"),
                        adhikarana = eObj.optString("adhikarana"),
                        moola = eObj.optString("moola"),
                        bhashya = eObj.optString("bhashya"),
                        teeka = teekaFallback,
                        teekas = teekasMap
                    )
                }
                Chapter(
                    number = cObj.optInt("number", cIdx + 1),
                    titleSa = cObj.optString("titleSa"),
                    titleEn = cObj.optString("titleEn"),
                    entries = entries
                )
            }
            ScriptureBook(
                id = obj.optString("id"),
                collection = obj.optString("collection", "prasthana"),
                category = obj.optString("category"),
                titleSa = obj.optString("titleSa"),
                titleEn = obj.optString("titleEn"),
                authorSa = obj.optString("authorSa"),
                proseLabelSa = obj.optString("proseLabelSa").ifBlank { "श्रीशाङ्करभाष्यम्" },
                teekaNameSa = obj.optString("teekaNameSa"),
                teekaOptions = teekaOptions,
                chapters = chapters,
                chapterUnitSa = obj.optString("chapterUnitSa", ""),
                chapterUnitPluralSa = obj.optString("chapterUnitPluralSa", "")
            ).also { bookCache[fileName] = it }
        } catch (e: Exception) {
            null
        }
    }

    /// True while the search that opened the book has not been replaced by the
    /// next one: typing another letter starts a new search, and a scan that kept
    /// going left two of them reading the corpus at once.
    private suspend fun stillWanted(): Boolean =
        kotlinx.coroutines.currentCoroutineContext()[kotlinx.coroutines.Job]?.isActive != false

    suspend fun searchAllBooks(catalog: List<CatalogItem>, rawQuery: String): List<GlobalSearchHit> {
        val query = rawQuery.trim()
        if (query.length < 2) return emptyList()
        val hits = ArrayList<GlobalSearchHit>()
        for (item in catalog) {
            // Typing one more letter starts the next search: the one before it
            // must stop, or several scans of the whole corpus run at once and
            // the app dies for it.
            if (!stillWanted()) return emptyList()
            val book = loadBook(item.file) ?: continue
            val teekaNames = book.teekaOptions.associate { it.id to it.nameSa }
            // A word like *brahma* matches thousands of verses in one grantha
            // alone, and every row holds the whole verse it was found in: the
            // answer grew to tens of thousands of verses and the app was killed
            // for memory — half a minute of nothing, then a crash. Twenty rows
            // a grantha still name every grantha the word stands in.
            var rowsHere = 0
            thisBook@ for (ch in book.chapters) {
                if (!stillWanted()) return emptyList()
                for (entry in ch.entries) {
                    // One row per place, as macOS lists them: the words in the
                    // moola, in the bhashya, and in each tika, each row naming
                    // the layer it was found in. A verse that only matched in
                    // its heading or adhikarana carries no line to read, so it
                    // answers with no row, as on macOS.
                    val places = verseMatches(entry, query, book.proseLabelSa, teekaNames)
                    for ((index, place) in places.withIndex()) {
                        hits.add(
                            GlobalSearchHit(
                                catalogItem = item,
                                chapterNumber = ch.number,
                                chapterTitleSa = ch.titleSa,
                                entry = entry,
                                layerSa = place.layerSa,
                                layerEn = place.layerEn,
                                layerId = place.layerId,
                                matchIndex = index,
                                snippet = place.snippet
                            )
                        )
                        rowsHere++
                    }
                    if (rowsHere >= SEARCH_ROWS_PER_BOOK) break@thisBook
                }
            }
            // Let go of the book before the next one is opened: letting them
            // go only at the end meant all forty stood in memory together
            // while the search ran — the peak was the whole corpus, and the
            // app was killed for it.
            bookCache.remove(item.file)
        }
        return hits
    }

    fun getFontSize(): Float = prefs.getFloat("font_size", DEFAULT_FONT_SIZE)
    fun saveFontSize(size: Float) = prefs.edit().putFloat("font_size", size).apply()

    fun getSepiaWarmth(): Float = prefs.getFloat("sepia_warmth", DEFAULT_SEPIA_WARMTH).coerceIn(0f, 1f)
    fun saveSepiaWarmth(warmth: Float) = prefs.edit().putFloat("sepia_warmth", warmth.coerceIn(0f, 1f)).apply()

    fun getLineSpacing(): Float = prefs.getFloat("line_spacing", DEFAULT_LINE_SPACING).coerceIn(1.3f, 2.0f)
    fun saveLineSpacing(spacing: Float) = prefs.edit().putFloat("line_spacing", spacing.coerceIn(1.3f, 2.0f)).apply()

    fun getTheme(): ReadingTheme {
        val name = prefs.getString("theme", ReadingTheme.SYSTEM.name) ?: ReadingTheme.SYSTEM.name
        return runCatching { ReadingTheme.valueOf(name) }.getOrDefault(ReadingTheme.SYSTEM)
    }

    fun saveTheme(theme: ReadingTheme) = prefs.edit().putString("theme", theme.name).apply()

    fun getUiLanguage(): String = prefs.getString("ui_language", "sa") ?: "sa"

    fun saveUiLanguage(code: String) =
        prefs.edit().putString("ui_language", if (code == "en") "en" else "sa").apply()

    // Reader immersion / navigation preferences. Safe defaults throughout.
    // Hiding the top bar defaults ON (user decision, 2026-12-14); anyone who
    // has stored an explicit choice keeps it.
    fun getHideTopBar(): Boolean = prefs.getBoolean("reader_hide_top_bar", true)
    fun saveHideTopBar(hide: Boolean) = prefs.edit().putBoolean("reader_hide_top_bar", hide).apply()

    /** Landscape only: the top bar goes with the bottom one, so a rotated page
     *  is nothing but text. On by default; portrait keeps its top bar. */
    fun getLandscapeHideTopBar(): Boolean =
        prefs.getBoolean("reader_landscape_hide_top_bar", true)
    fun saveLandscapeHideTopBar(hide: Boolean) =
        prefs.edit().putBoolean("reader_landscape_hide_top_bar", hide).apply()

    fun getAutoHideSeconds(): Int {
        val value = prefs.getInt("reader_auto_hide_seconds", 0)
        return if (value == 3 || value == 5) value else 0
    }

    fun saveAutoHideSeconds(seconds: Int) =
        prefs.edit().putInt("reader_auto_hide_seconds", if (seconds == 3 || seconds == 5) seconds else 0).apply()

    /** 1.0 is the Material scale; the sheet offers a few steps above it. */
    /** The bundled Eczar serif is the page's face unless this is off. */
    fun getGranthaFont(): Boolean = prefs.getBoolean("grantha_font", true)

    fun saveGranthaFont(on: Boolean) = prefs.edit().putBoolean("grantha_font", on).apply()

    fun getUiScale(): Float = prefs.getFloat("ui_scale", DEFAULT_UI_SCALE).coerceIn(1f, 1.3f)
    fun saveUiScale(scale: Float) =
        prefs.edit().putFloat("ui_scale", scale.coerceIn(1f, 1.3f)).apply()

    fun getHapticsEnabled(): Boolean = prefs.getBoolean("haptics", true)
    fun saveHapticsEnabled(enabled: Boolean) =
        prefs.edit().putBoolean("haptics", enabled).apply()

    fun getTapZonesEnabled(): Boolean = prefs.getBoolean("reader_tap_zones", true)
    fun saveTapZonesEnabled(enabled: Boolean) =
        prefs.edit().putBoolean("reader_tap_zones", enabled).apply()

    fun getPageAnimation(): Boolean = prefs.getBoolean("reader_page_animation", false)
    fun savePageAnimation(enabled: Boolean) =
        prefs.edit().putBoolean("reader_page_animation", enabled).apply()

    fun getVolumeKeysEnabled(): Boolean = prefs.getBoolean("reader_volume_keys", false)
    fun saveVolumeKeysEnabled(enabled: Boolean) =
        prefs.edit().putBoolean("reader_volume_keys", enabled).apply()

    fun getKeepScreenOn(): Boolean = prefs.getBoolean("reader_keep_screen_on", false)
    fun saveKeepScreenOn(enabled: Boolean) =
        prefs.edit().putBoolean("reader_keep_screen_on", enabled).apply()

    fun getOrientationLock(): OrientationLock =
        OrientationLock.fromCode(prefs.getString("reader_orientation", OrientationLock.AUTO.code))

    fun saveOrientationLock(mode: OrientationLock) =
        prefs.edit().putString("reader_orientation", mode.code).apply()

    /** Window brightness in 0f..1f, or -1f to follow the system setting. */
    fun getBrightness(): Float = prefs.getFloat("reader_brightness", -1f).coerceIn(-1f, 1f)
    fun saveBrightness(brightness: Float) =
        prefs.edit().putFloat("reader_brightness", brightness.coerceIn(-1f, 1f)).apply()

    fun hasCompletedOnboarding(): Boolean = prefs.getBoolean("onboarding_completed", false)
    fun markOnboardingCompleted() = prefs.edit().putBoolean("onboarding_completed", true).apply()

    /**
     * How far a book has been read, kept beside the last position so the
     * library can show it without opening the book's JSON.
     *
     * Stored as `chapter|percent`, one key per book: a book never opened has
     * no key at all, which is how the library tells "not started" from
     * "started at the first verse".
     */
    fun saveBookProgress(
        bookId: String,
        chapterNumber: Int,
        entryId: String,
        percent: Int,
        heading: String
    ) {
        // The heading is the place in the grantha's own units, and the entry is
        // what opening the grantha has to scroll to, so the library both says
        // where reading stopped and takes the reader back there.
        val clean = heading.replace("|", " ").take(120)
        prefs.edit()
            .putString(
                "progress_$bookId",
                "$chapterNumber|${percent.coerceIn(0, 100)}|${entryId.replace("|", "")}|$clean"
            )
            .apply()
    }

    /** Where a book was left, or null if it has never been opened. */
    fun getBookProgress(bookId: String): BookProgress? {
        val raw = prefs.getString("progress_$bookId", null) ?: return null
        val parts = raw.split("|")
        val chapter = parts.getOrNull(0)?.toIntOrNull() ?: return null
        // A record written before the verse was kept holds only the chapter and
        // the percentage; it still opens the grantha at that chapter.
        return BookProgress(
            chapter = chapter,
            percent = parts.getOrNull(1)?.toIntOrNull() ?: 0,
            heading = parts.getOrElse(3) { "" },
            entryId = parts.getOrNull(2)?.takeIf { parts.size >= 3 } ?: ""
        )
    }

    /** Every book's progress, for the library list. */
    fun getAllBookProgress(catalog: List<CatalogItem>): Map<String, BookProgress> =
        catalog.mapNotNull { item -> getBookProgress(item.id)?.let { item.id to it } }.toMap()

    fun saveLastRead(bookId: String, chapterNumber: Int, entryId: String? = null) {
        val editor = prefs.edit()
            .putString("last_book", bookId)
            .putInt("last_chapter", chapterNumber)
        if (entryId.isNullOrBlank()) {
            editor.remove("last_entry")
        } else {
            editor.putString("last_entry", entryId)
        }
        editor.apply()
    }

    fun getLastRead(): LastReadPosition? {
        val id = prefs.getString("last_book", null) ?: return null
        val ch = prefs.getInt("last_chapter", 1)
        val entry = prefs.getString("last_entry", null)
        return LastReadPosition(id, ch, entry)
    }

    fun getBookmarks(): List<BookmarkItem> {
        val raw = prefs.getString("bookmarks", "[]") ?: "[]"
        return try {
            val arr = JSONArray(raw)
            List(arr.length()) { i ->
                val o = arr.getJSONObject(i)
                BookmarkItem(
                    bookId = o.optString("bookId"),
                    bookTitleSa = o.optString("bookTitleSa"),
                    chapterNumber = o.optInt("chapterNumber", 1),
                    entryId = o.optString("entryId"),
                    heading = o.optString("heading"),
                    preview = o.optString("preview")
                )
            }
        } catch (e: Exception) {
            emptyList()
        }
    }

    fun toggleBookmark(item: BookmarkItem): List<BookmarkItem> {
        val current = getBookmarks().toMutableList()
        val existingIdx = current.indexOfFirst {
            it.bookId == item.bookId && it.chapterNumber == item.chapterNumber && it.entryId == item.entryId
        }
        if (existingIdx >= 0) {
            current.removeAt(existingIdx)
        } else {
            current.add(0, item)
        }
        val arr = JSONArray()
        current.forEach { b ->
            arr.put(
                JSONObject().apply {
                    put("bookId", b.bookId)
                    put("bookTitleSa", b.bookTitleSa)
                    put("chapterNumber", b.chapterNumber)
                    put("entryId", b.entryId)
                    put("heading", b.heading)
                    put("preview", b.preview)
                }
            )
        }
        prefs.edit().putString("bookmarks", arr.toString()).apply()
        return current
    }
}
