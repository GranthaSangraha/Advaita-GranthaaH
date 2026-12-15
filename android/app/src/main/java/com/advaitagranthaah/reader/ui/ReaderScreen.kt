package com.advaitagranthaah.reader.ui

import android.content.res.Configuration
import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import android.content.Context
import android.hardware.Sensor
import android.hardware.SensorEvent
import android.hardware.SensorEventListener
import android.hardware.SensorManager
import androidx.compose.foundation.ExperimentalFoundationApi
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.border
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.gestures.awaitEachGesture
import androidx.compose.foundation.gestures.awaitFirstDown
import androidx.compose.foundation.gestures.animateScrollBy
import androidx.compose.foundation.gestures.scrollBy
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.foundation.lazy.LazyListState
import androidx.compose.foundation.lazy.LazyRow
import androidx.compose.foundation.lazy.grid.GridCells
import androidx.compose.foundation.lazy.grid.LazyVerticalGrid
import androidx.compose.foundation.lazy.grid.items
import androidx.compose.foundation.lazy.grid.rememberLazyGridState
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowLeft
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowRight
import androidx.compose.material.icons.filled.BookmarkBorder
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Menu
import androidx.compose.material.icons.filled.MoreVert
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material.icons.filled.Search
import androidx.compose.material.icons.filled.TextFields
import androidx.compose.material.icons.filled.ViewColumn
import androidx.compose.material.icons.filled.ScreenRotation
import androidx.compose.material.icons.filled.Info
import androidx.compose.material.icons.filled.Public
import androidx.compose.material.icons.filled.Save
import androidx.compose.material.icons.filled.Settings
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.hapticfeedback.HapticFeedbackType
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.layout.onGloballyPositioned
import androidx.compose.ui.layout.positionInWindow
import androidx.compose.ui.platform.LocalClipboardManager
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.LocalHapticFeedback
import androidx.compose.ui.platform.LocalConfiguration
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.res.painterResource
import com.advaitagranthaah.reader.R
import androidx.compose.ui.unit.IntOffset
import androidx.compose.ui.window.Popup
import androidx.compose.ui.window.PopupProperties
import androidx.compose.ui.text.AnnotatedString
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.advaitagranthaah.reader.data.DEFAULT_FONT_SIZE
import com.advaitagranthaah.reader.data.DEFAULT_LINE_SPACING
import com.advaitagranthaah.reader.data.DEFAULT_SEPIA_WARMTH
import com.advaitagranthaah.reader.data.DEFAULT_UI_SCALE
import com.advaitagranthaah.reader.data.OrientationLock
import com.advaitagranthaah.reader.model.BookmarkItem
import com.advaitagranthaah.reader.model.CatalogItem
import com.advaitagranthaah.reader.model.GlobalSearchHit
import com.advaitagranthaah.reader.model.ReadingTheme
import com.advaitagranthaah.reader.model.ScriptureBook
import com.advaitagranthaah.reader.model.TeekaOption
import com.advaitagranthaah.reader.model.VerseEntry
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
import kotlin.math.abs
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.delay
import kotlinx.coroutines.withContext
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.flow.distinctUntilChanged
import kotlinx.coroutines.launch

/** One verse the search found, with every place the query occurs in it. */
private data class VerseSearchHit(
    val chapterNumber: Int,
    val chapterTitleSa: String,
    val entry: VerseEntry,
    val matches: List<VerseMatch>
)

/** The verses of one grantha, for a search that was widened to all of them. */
private data class GranthaSearchGroup(val item: CatalogItem, val verses: List<VerseSearchHit>)

private data class FlatEntry(val chapterNumber: Int, val entry: VerseEntry)

internal enum class CopyMode { VISIBLE, MANTRA, MANTRA_WITH_TEEKA, SECTION, DIVISION }

private const val MAX_CLIP_BYTES = 600_000

private data class OversizedCopy(
    val fullText: String,
    val scopeSa: String,
    val scopeEn: String,
    val sizeMb: String,
    val fallbackText: String?,
    val fallbackScopeSa: String,
    val fallbackScopeEn: String,
    val suggestedFileName: String
)

/** English label for a division using the grantha's own word (khanda, adhyaya, …). */
private fun divisionMenuUnitEn(saUnit: String): String = when (saUnit) {
    "अध्यायः" -> "adhyaya"
    "खण्डः" -> "khanda"
    "विभागः" -> "part"
    "प्रश्नः" -> "prashna"
    "मुण्डकम्" -> "mundaka"
    "वल्ली" -> "valli"
    "परिच्छेदः" -> "pariccheda"
    "प्रकरणम्" -> "prakarana"
    "स्तोत्रम्" -> "stotra"
    "सूत्रम्" -> "sutra"
    else -> "section"
}

private val BRAHMANA_BOOK_IDS = setOf("brihadaranyaka", "chandogya", "aitareya")

private fun innerSectionUnitSa(bookId: String, subSection: String): String = when {
    bookId == "brahmasutra" -> "पादः"
    bookId in BRAHMANA_BOOK_IDS -> "ब्राह्मणम्"
    bookId == "taittiriya" -> "अनुवाकः"
    subSection.contains("ब्राह्मण") -> "ब्राह्मणम्"
    subSection.contains("पाद") -> "पादः"
    subSection.contains("वल्ली") -> "वल्ली"
    subSection.contains("खण्ड") -> "खण्डः"
    subSection.contains("प्रश्न") -> "प्रश्नः"
    subSection.contains("विभाग") -> "विभागः"
    else -> "विभागः"
}

private fun innerSectionUnitEn(bookId: String, subSection: String): String = when {
    bookId == "brahmasutra" -> "pada"
    bookId in BRAHMANA_BOOK_IDS -> "brahmana"
    bookId == "taittiriya" -> "anuvaka"
    subSection.contains("ब्राह्मण") -> "brahmana"
    subSection.contains("पाद") -> "pada"
    subSection.contains("वल्ली") -> "valli"
    subSection.contains("खण्ड") -> "khanda"
    subSection.contains("प्रश्न") -> "question"
    subSection.contains("विभाग") -> "section"
    else -> "section"
}

/** "Whole <unit>" in Sanskrit, agreeing with the unit's gender. */
internal fun wholeSa(unitSa: String): String = when {
    unitSa.endsWith("म्") -> "पूर्णं $unitSa"
    unitSa.endsWith("ी") -> "पूर्णा $unitSa"
    else -> "पूर्णः $unitSa"
}

@OptIn(ExperimentalMaterial3Api::class, ExperimentalFoundationApi::class)
@Composable
fun ReaderScreen(
    book: ScriptureBook,
    initialChapter: Int,
    initialEntryId: String? = null,
    initialHighlightQuery: String? = null,
    initialTeekaId: String? = null,
    granthaFont: Boolean = true,
    onGranthaFontChanged: (Boolean) -> Unit = {},
    fontSize: Float,
    sepiaWarmth: Float,
    lineSpacing: Float,
    readingTheme: ReadingTheme,
    uiLanguage: UiLanguage,
    onUiLanguageChanged: (UiLanguage) -> Unit,
    uiScale: Float = DEFAULT_UI_SCALE,
    onUiScaleChanged: (Float) -> Unit = {},
    bookmarks: List<BookmarkItem>,
    onBack: () -> Unit,
    onChapterChanged: (Int) -> Unit,
    onPositionChanged: (chapter: Int, entryId: String) -> Unit,
    /// How far into the book the reader has reached, as a whole percentage, so
    /// the library can show a bar for every grantha that has been opened.
    onProgressChanged: (chapter: Int, entryId: String, percent: Int, heading: String) -> Unit =
        { _, _, _, _ -> },
    onFontSizeChanged: (Float) -> Unit,
    onSepiaWarmthChanged: (Float) -> Unit,
    onLineSpacingChanged: (Float) -> Unit,
    onThemeChanged: (ReadingTheme) -> Unit,
    onToggleBookmark: (BookmarkItem) -> Unit,
    tapZonesEnabled: Boolean = true,
    onTapZonesEnabledChanged: (Boolean) -> Unit = {},
    hapticsEnabled: Boolean = true,
    onHapticsEnabledChanged: (Boolean) -> Unit = {},
    pageAnimationEnabled: Boolean = false,
    onPageAnimationEnabledChanged: (Boolean) -> Unit = {},
    volumeKeysEnabled: Boolean = false,
    onVolumeKeysEnabledChanged: (Boolean) -> Unit = {},
    keepScreenOn: Boolean = false,
    onKeepScreenOnChanged: (Boolean) -> Unit = {},
    hideTopBar: Boolean = true,
    onHideTopBarChanged: (Boolean) -> Unit = {},
    landscapeHideTopBar: Boolean = true,
    onLandscapeHideTopBarChanged: (Boolean) -> Unit = {},
    autoHideSeconds: Int = 0,
    onAutoHideSecondsChanged: (Int) -> Unit = {},
    orientationLock: OrientationLock = OrientationLock.AUTO,
    onOrientationLockChanged: (OrientationLock) -> Unit = {},
    readerSensorOverride: Boolean = false,
    deviceSideways: Boolean = false,
    onReaderSensorOverride: (Boolean) -> Unit = {},
    brightness: Float = -1f,
    onBrightnessChanged: (Float) -> Unit = {},
    onSearchAll: (suspend (String) -> List<GlobalSearchHit>)? = null,
    onOpenBook: ((CatalogItem, Int, String?, String?, String?) -> Unit)? = null,
    onPageTurnHandlerChanged: (((Boolean) -> Unit)?) -> Unit = {}
) {
    val lang = uiLanguage
    var showMoola by remember { mutableStateOf(true) }
    var showBhashya by remember { mutableStateOf(true) }

    val teekaOptions = remember(book.id) { book.teekaOptions }
    var enabledTeekas by remember(book.id, initialTeekaId) {
        val defaultTeeka = when {
            teekaOptions.isEmpty() -> emptySet()
            book.id == "brahmasutra" && teekaOptions.any { it.id == "RP" } -> setOf("RP")
            else -> setOf(teekaOptions.first().id)
        }
        // A grantha opened from a search shows the ṭīkā the words were found
        // in, which may not be the one this book usually opens with.
        val wanted = initialTeekaId
        mutableStateOf(
            if (wanted != null && teekaOptions.any { it.id == wanted }) defaultTeeka + wanted
            else defaultTeeka
        )
    }

    var showSettingsSheet by remember { mutableStateOf(false) }
    var showBookmarksSheet by remember { mutableStateOf(false) }
    val drawerState = rememberDrawerState(initialValue = DrawerValue.Closed)
    var showSearch by remember { mutableStateOf(false) }
    var searchQuery by remember { mutableStateOf("") }
    var activeHighlightQuery by remember(book.id, initialHighlightQuery) {
        mutableStateOf(initialHighlightQuery.orEmpty())
    }
    var pendingScrollEntryId by remember(book.id) { mutableStateOf<String?>(null) }
    var collapsedEntries by remember(book.id) { mutableStateOf(emptySet<String>()) }

    val config = LocalConfiguration.current
    val isTablet = config.smallestScreenWidthDp >= 600
    val isLandscape = config.orientation == Configuration.ORIENTATION_LANDSCAPE
    val useTwoPane = isTablet && config.screenWidthDp >= 840
    // A phone has no room for the contents beside the page, but a landscape one
    // has room for two columns of scripture, as the tablet shows.
    val splitColumns = isTablet || (isLandscape && config.screenWidthDp >= 600)

    // Reader chrome visibility. `barsVisible` drives the bottom bar. The top bar
    // follows it when Hide top bar is on, and in landscape too unless that
    // switch is off, so a rotated page is nothing but text.
    val topBarFades = hideTopBar || (landscapeHideTopBar && isLandscape)
    var barsVisible by remember(topBarFades) { mutableStateOf(!topBarFades) }
    var chromeRevealTick by remember { mutableIntStateOf(0) }
    val topBarVisible = !topBarFades || barsVisible

    var showTabletToc by remember { mutableStateOf(true) }
    var sideBySide by remember(book.id) { mutableStateOf(true) }
    // Half and half until the reader drags the rule between the columns.
    var splitFraction by remember { mutableFloatStateOf(0.5f) }
    // The answer stays while the reader is on the verse it opened, so going
    // back to the search costs one tap and brings the query with it.
    var showResults by remember { mutableStateOf(false) }
    // The words around the hit that was opened, shown at the head of its verse
    // so a long ṭīkā does not have to be scrolled to find them.
    var foundSnippet by remember { mutableStateOf<String?>(null) }
    // Which text the words were found in, so the strip in the verse names it.
    var foundSnippetLayer by remember { mutableStateOf<String?>(null) }
    var foundSnippetEntryId by remember { mutableStateOf<String?>(null) }
    // Opening a hit lands on the line its words stand on, even a pageful down
    // inside a long ṭīkā, so they are read rather than hunted for.
    var hitAnchor by remember(book.id, initialEntryId, initialHighlightQuery, initialTeekaId) {
        mutableStateOf(
            initialHighlightQuery
                ?.takeIf { initialEntryId != null && it.isNotBlank() }
                ?.let { HitAnchor(it.trim(), initialTeekaId.orEmpty()) }
        )
    }
    var hitAnchorEntryId by remember(book.id, initialEntryId) {
        mutableStateOf(if (hitAnchor != null) initialEntryId else null)
    }
    // Where the page itself stands, so a line's place on the screen can be read
    // as how far the page has to move.
    var pageTopWindow by remember { mutableFloatStateOf(0f) }
    var pageHeight by remember { mutableFloatStateOf(0f) }
    // The page's own inset, which every verse starts below.
    val pageInsetPx = with(LocalDensity.current) { 12.dp.toPx() }
    // Where the verse that holds the opened hit stands, measured in the same
    // pass as the line inside it, so their difference is a place inside the
    // verse and never a place on the moving page.
    var verseTopWindow by remember { mutableFloatStateOf(0f) }
    // Bumped by a tap on the found words, so the page jumps there again.
    var hitJumpTick by remember { mutableIntStateOf(0) }
    // True while a hit's jump is still landing, so a report from
    // the top of the page is not taken for where reading stopped.
    var jumpingToHit by remember { mutableStateOf(false) }
    val showingResults = searchQuery.isNotBlank() && showResults

    // The page in the face the reader chose: the bundled serif, or the phone's.
    val pageFamily = scriptureFamily(granthaFont)

    val listState = remember(book.id) { LazyListState() }
    val snackbarHostState = remember { SnackbarHostState() }
    val scope = rememberCoroutineScope()
    val haptic = LocalHapticFeedback.current
    val clipboard = LocalClipboardManager.current
    val context = LocalContext.current
    var oversizedCopy by remember { mutableStateOf<OversizedCopy?>(null) }
    var showJumpMenu by remember { mutableStateOf(false) }
    var showOverflowMenu by remember { mutableStateOf(false) }
    var pendingSaveText by remember { mutableStateOf<String?>(null) }
    val saveTextLauncher = rememberLauncherForActivityResult(
        ActivityResultContracts.CreateDocument("text/plain")
    ) { uri ->
        val text = pendingSaveText
        pendingSaveText = null
        if (uri != null && text != null) {
            scope.launch {
                val saved = withContext(Dispatchers.IO) {
                    runCatching {
                        context.contentResolver.openOutputStream(uri)?.use {
                            it.write(text.toByteArray(Charsets.UTF_8))
                        }
                    }.isSuccess
                }
                snackbarHostState.showSnackbar(
                    t(lang, if (saved) "रक्षितम्" else "रक्षणं न जातम्", if (saved) "Saved" else "Could not save")
                )
            }
        }
    }

    val flatEntries = remember(book) {
        book.chapters.flatMap { ch -> ch.entries.map { FlatEntry(ch.number, it) } }
    }
    val visibleFlat by remember(flatEntries) {
        derivedStateOf { flatEntries.getOrNull(listState.firstVisibleItemIndex) }
    }
    val currentChapterNum = visibleFlat?.chapterNumber
        ?: initialChapter.coerceIn(1, maxOf(1, book.chapters.size))
    val chapter = book.chapters.find { it.number == currentChapterNum } ?: book.chapters.firstOrNull()

    LaunchedEffect(currentChapterNum) {
        onChapterChanged(currentChapterNum)
    }

    // Auto follows the device's light or dark mode; see Theme.kt.
    val effectiveTheme = resolveReadingTheme(readingTheme, isSystemInDarkTheme())
    // One palette for the page, the chrome and the library; see Theme.kt.
    val palette = readingPalette(effectiveTheme, sepiaWarmth)
    val bgColor = palette.page
    val cardColor = palette.surface
    val textColor = palette.text
    val accentColor = palette.accent

    val entries = remember(flatEntries, currentChapterNum) {
        flatEntries.filter { it.chapterNumber == currentChapterNum }.map { it.entry }
    }
    val bookBookmarks = remember(bookmarks, book.id) { bookmarks.filter { it.bookId == book.id } }

    // Search answers with every place the query occurs — in this grantha by
    // default, in all of them on request — one line per occurrence, so a word
    // that sits three times in a ṭīkā answers three times.
    val proseLabelSa = book.proseLabelSa.ifBlank { "श्रीशाङ्करभाष्यम्" }
    val teekaNameById = remember(book.id) {
        book.teekaOptions.associate { it.id to it.nameSa }
    }

    // Opened from a search: the words that matched are worked out here too, so a
    // hit opened from the library shows them at the head of its verse.
    LaunchedEffect(book.id, initialEntryId, initialTeekaId) {
        val wantedId = initialEntryId ?: return@LaunchedEffect
        val entry = flatEntries.firstOrNull { it.entry.id == wantedId }?.entry
            ?: return@LaunchedEffect
        val q = (initialHighlightQuery ?: searchQuery).trim()
        if (q.length < 2) return@LaunchedEffect
        val matches = verseMatches(entry, q, proseLabelSa, teekaNameById)
        val match = matches.firstOrNull { it.layerId == initialTeekaId }
            ?: matches.firstOrNull()
            ?: return@LaunchedEffect
        foundSnippet = match.snippet
        foundSnippetEntryId = wantedId
    }
    var searchAllGranthas by remember { mutableStateOf(false) }

    // A pause while the query is being typed, so a whole-grantha search is not
    // repeated for every letter.
    var settledQuery by remember { mutableStateOf("") }
    var otherHits by remember(settledQuery) { mutableStateOf<List<GlobalSearchHit>>(emptyList()) }
    var isSearchingOther by remember(searchAllGranthas, settledQuery) { mutableStateOf(false) }
    LaunchedEffect(searchQuery) {
        if (searchQuery.isNotEmpty()) delay(140)
        settledQuery = searchQuery
    }

    LaunchedEffect(searchAllGranthas, settledQuery) {
        val q = settledQuery.trim()
        val run = onSearchAll
        if (!searchAllGranthas || q.length < 2 || run == null) {
            otherHits = emptyList()
            return@LaunchedEffect
        }
        isSearchingOther = true
        otherHits = run(q)
        isSearchingOther = false
    }

    val bookSearch = remember(book, settledQuery, proseLabelSa) {
        if (settledQuery.isBlank()) {
            emptyList()
        } else {
            buildList {
                for (ch in book.chapters) {
                    for (entry in ch.entries) {
                        val matches = verseMatches(entry, settledQuery, proseLabelSa, teekaNameById)
                        if (matches.isNotEmpty()) {
                            add(VerseSearchHit(ch.number, ch.titleSa, entry, matches))
                        }
                    }
                }
            }
        }
    }

    val otherSearch = remember(otherHits) {
        otherHits.groupBy { it.catalogItem.id }.values.map { hitsInBook ->
            // The repository returns one hit per occurrence, but the list key
            // identifies a verse. Keep one card per verse and use each snippet
            // already found by the search rather than scanning that verse again.
            val verses = hitsInBook.groupBy { it.chapterNumber to it.entry.id }.values.map { hitsInVerse ->
                val first = hitsInVerse.first()
                VerseSearchHit(
                    first.chapterNumber,
                    first.chapterTitleSa,
                    first.entry,
                    hitsInVerse.map { VerseMatch(it.layerSa, it.layerEn, it.snippet, it.layerId) }
                )
            }
            GranthaSearchGroup(hitsInBook.first().catalogItem, verses)
        }
    }
    val bookVerses = bookSearch.size
    val bookMatches = bookSearch.sumOf { it.matches.size }
    val otherVerses = otherSearch.sumOf { it.verses.size }
    val otherMatches = otherSearch.sumOf { g -> g.verses.sumOf { it.matches.size } }

    val subSections = remember(chapter) {
        val seen = LinkedHashSet<String>()
        val result = mutableListOf<Pair<String, String>>()
        for (e in entries) {
            if (e.subSection.isNotBlank() && seen.add(e.subSection)) {
                result.add(e.subSection to e.id)
            }
        }
        result
    }

    val activeSubSection = visibleFlat?.entry?.subSection ?: ""

    /// Writes the place the page opened at, as the card and the reading list
    /// read it: the chapter, the verse, and how far that is.
    fun recordPlace(index: Int) {
        val fe = flatEntries.getOrNull(index) ?: return
        onPositionChanged(fe.chapterNumber, fe.entry.id)
        val percent = if (flatEntries.isEmpty()) 0 else ((index + 1) * 100) / flatEntries.size
        val label = positionLabelSa(
            chapterNumber = fe.chapterNumber,
            chapterUnit = book.divisionSingular(),
            heading = fe.entry.heading
        )
        onProgressChanged(fe.chapterNumber, fe.entry.id, percent, label)
    }

    /// Puts the line an opened hit's words stand on in the middle of the page.
    ///
    /// Where the line stands *inside* the verse does not change however far the
    /// page has scrolled, so the verse is scrolled to again with that offset
    /// as the scroll's own offset: the page lands on the line in one move,
    /// with nothing measured against the page's moving edge and nothing left
    /// over to scroll by hand.
    suspend fun jumpToHitLine() {
        val anchor = hitAnchor ?: return
        val targetId = hitAnchorEntryId ?: return
        val targetIndex = flatEntries.indexOfFirst { it.entry.id == targetId }
        if (targetIndex < 0) return
        // The verse first, so its prose is laid out and the line is measured.
        listState.scrollToItem(targetIndex)
        jumpingToHit = true
        for (attempt in 1..6) {
            delay(120)
            val top = anchor.lineTop
            val height = anchor.lineHeight
            val viewportHeight = pageHeight
            if (top.isNaN() || height <= 0f || viewportHeight <= 0f) continue
            val inVerse = top - verseTopWindow
            val offset = inVerse + height / 2f - viewportHeight / 2f
            listState.scrollToItem(targetIndex, offset.toInt())
            break
        }
        // The page has settled: the place it now shows is where reading is.
        delay(400)
        jumpingToHit = false
    }

    LaunchedEffect(pendingScrollEntryId, flatEntries) {
        val targetId = pendingScrollEntryId ?: return@LaunchedEffect
        val targetIndex = flatEntries.indexOfFirst { it.entry.id == targetId }
        if (targetIndex >= 0) {
            listState.scrollToItem(targetIndex)
            // The place is where the page opened, whatever a frame reports
            // before the scroll has landed: it is written after the page has
            // settled, so the card says where reading actually is.
            delay(400)
            recordPlace(targetIndex)
            // The verse is on the page; its matched line may still be a
            // pageful down inside a long ṭīkā.
            jumpToHitLine()
            // Cleared last: clearing it before cancelled this effect half way
            // through, so the place was never written and the hit's line was
            // never centred.
            pendingScrollEntryId = null
        }
    }

    // Tapping the found words in the page asks for the same jump again.
    LaunchedEffect(hitJumpTick) {
        if (hitJumpTick > 0) jumpToHitLine()
    }

    // Where the page opens is settled once, when the grantha does. The chapter
    // is written back as reading goes on, so keying this on it ran the opening
    // again as soon as the page reached another chapter: a verse touched there
    // sent the page to that chapter's first verse — the first tap after
    // choosing a section opened at 4.1 instead of the verse touched, once.
    val openingChapter = remember(book.id) { initialChapter }
    val openingEntryId = remember(book.id) { initialEntryId }
    LaunchedEffect(book.id) {
        val targetIndex = if (openingEntryId != null) {
            flatEntries.indexOfFirst { it.entry.id == openingEntryId }
        } else {
            flatEntries.indexOfFirst { it.chapterNumber == openingChapter }
        }
        if (targetIndex >= 0) listState.scrollToItem(targetIndex)
    }

    // Persist the verse that is actually being read (debounced so scrolling does
    // not write on every frame).
    val latestOnPositionChanged by rememberUpdatedState(onPositionChanged)
    val latestOnProgressChanged by rememberUpdatedState(onProgressChanged)
    LaunchedEffect(flatEntries) {
        snapshotFlow { listState.firstVisibleItemIndex }
            .distinctUntilChanged()
            .collectLatest { index ->
                delay(400)
                if (jumpingToHit) return@collectLatest
                flatEntries.getOrNull(index)?.let { fe ->
                    latestOnPositionChanged(fe.chapterNumber, fe.entry.id)
                    // The verse is one of the book's entries, so the place it
                    // stands at is how far the book has been read.
                    val percent = if (flatEntries.isEmpty()) 0
                        else ((index + 1) * 100) / flatEntries.size
                    // Where it stopped, in the grantha's own units, and which
                    // verse of the chapter that is.
                    val label = positionLabelSa(
                        chapterNumber = fe.chapterNumber,
                        chapterUnit = book.divisionSingular(),
                        heading = fe.entry.heading
                    )
                    latestOnProgressChanged(fe.chapterNumber, fe.entry.id, percent, label)
                }
            }
    }

    val activeSubIdx = subSections.indexOfFirst { it.first == activeSubSection }

    fun pageStepPx(): Float {
        val info = listState.layoutInfo
        val viewport = (info.viewportEndOffset - info.viewportStartOffset).toFloat()
        return if (viewport > 0f) viewport * 0.9f else 0f
    }

    fun advancePage(forward: Boolean) {
        val delta = pageStepPx()
        if (delta <= 0f) return
        if (hapticsEnabled) haptic.performHapticFeedback(HapticFeedbackType.TextHandleMove)
        if (forward) {
            if (listState.canScrollForward) {
                scope.launch {
                    if (pageAnimationEnabled) listState.animateScrollBy(delta)
                    else listState.scrollBy(delta)
                }
            }
        } else {
            if (listState.canScrollBackward) {
                scope.launch {
                    if (pageAnimationEnabled) listState.animateScrollBy(-delta)
                    else listState.scrollBy(-delta)
                }
            }
        }
    }

    fun jumpToChapter(forward: Boolean) {
        if (forward) {
            val nextStart = flatEntries.indexOfFirst { it.chapterNumber > currentChapterNum }
            if (nextStart >= 0) scope.launch { listState.scrollToItem(nextStart) }
        } else {
            val firstIdx = flatEntries.indexOfFirst { it.chapterNumber == currentChapterNum }
            if (firstIdx <= 0) return
            val prevChapterNum = flatEntries[firstIdx - 1].chapterNumber
            val lastIdx = flatEntries.indexOfLast { it.chapterNumber == prevChapterNum }
            if (lastIdx >= 0) scope.launch { listState.scrollToItem(lastIdx) }
        }
    }

    fun jumpToSubSection(forward: Boolean) {
        val target = subSections.getOrNull(if (forward) activeSubIdx + 1 else activeSubIdx - 1)
        if (target != null) {
            val idx = flatEntries.indexOfFirst { it.entry.id == target.second }
            if (idx >= 0) scope.launch { listState.scrollToItem(idx) }
        } else {
            jumpToChapter(forward)
        }
    }

    // First verse of every adhikarana run, so the arrows beside a mantra can
    // step between adhikaranas without scanning the book on each row.
    val adhikaranaStarts = remember(flatEntries) {
        flatEntries.indices.filter { i ->
            val adh = flatEntries[i].entry.adhikarana
            adh.isNotBlank() && (i == 0 || flatEntries[i - 1].entry.adhikarana != adh)
        }
    }

    fun jumpToPrevAdhikaranam(fromIndex: Int) {
        val pos = adhikaranaStarts.binarySearch(fromIndex)
            .let { if (it >= 0) it else -(it + 1) - 1 }
        val target = adhikaranaStarts.getOrNull(pos - 1) ?: return
        scope.launch { listState.scrollToItem(target) }
    }

    fun jumpToNextAdhikaranam(fromIndex: Int) {
        val pos = adhikaranaStarts.binarySearch(fromIndex)
            .let { if (it >= 0) it else -(it + 1) - 1 }
        val target = adhikaranaStarts.getOrNull(pos + 1) ?: return
        scope.launch { listState.scrollToItem(target) }
    }

    fun jumpToPrevVerse(fromIndex: Int) {
        if (fromIndex > 0) scope.launch { listState.scrollToItem(fromIndex - 1) }
    }

    fun jumpToNextVerse(fromIndex: Int) {
        if (fromIndex < flatEntries.lastIndex) {
            scope.launch { listState.scrollToItem(fromIndex + 1) }
        }
    }

    val canPageBackward by remember {
        derivedStateOf { listState.canScrollBackward }
    }
    val canPageForward by remember {
        derivedStateOf { listState.canScrollForward }
    }

    fun teekaContentFor(source: VerseEntry, opt: TeekaOption): String =
        source.teekas[opt.id]
            ?: ""

    fun buildEntryBlock(
        source: VerseEntry,
        includeMoola: Boolean,
        includeBhashya: Boolean,
        includeTeekas: Boolean
    ): String = buildString {
        if (includeMoola && source.moola.isNotBlank()) appendLine(source.moola)
        if (includeBhashya && source.bhashya.isNotBlank()) {
            if (isNotEmpty()) appendLine()
            appendLine("॥ ${book.proseLabelSa.ifBlank { "श्रीशाङ्करभाष्यम्" }} ॥")
            appendLine(source.bhashya)
        }
        if (includeTeekas) {
            teekaOptions.forEach { opt ->
                if (opt.id in enabledTeekas) {
                    val content = teekaContentFor(source, opt)
                    if (content.isNotBlank()) {
                        if (isNotEmpty()) appendLine()
                        appendLine("॥ ${opt.nameSa} ॥")
                        appendLine(content)
                    }
                }
            }
        }
    }.trim()

    fun formatEntriesForCopy(list: List<VerseEntry>): String =
        list.joinToString("\n\n") { sectionEntry ->
            val header = listOfNotNull(
                sectionEntry.adhikarana.takeIf { it.isNotBlank() },
                sectionEntry.heading.takeIf { it.isNotBlank() }
            ).joinToString(" • ")
            val block = buildEntryBlock(sectionEntry, true, true, true)
            if (header.isNotBlank()) "$header\n$block" else block
        }

    fun buildCopyText(
        mode: CopyMode,
        source: VerseEntry,
        chapterEntries: List<VerseEntry>,
        collapsed: Boolean
    ): String {
        val body = when (mode) {
            CopyMode.VISIBLE -> when {
                !showMoola && !showBhashya -> {
                    if (collapsed) {
                        source.heading
                    } else {
                        buildEntryBlock(source, false, false, true).ifBlank { source.heading }
                    }
                }
                collapsed -> buildEntryBlock(source, showMoola, false, false)
                else -> buildEntryBlock(source, showMoola, showBhashya, false)
            }
            CopyMode.MANTRA -> buildEntryBlock(source, true, true, false)
            CopyMode.MANTRA_WITH_TEEKA -> buildEntryBlock(source, true, true, true)
            CopyMode.SECTION -> formatEntriesForCopy(
                if (source.subSection.isNotBlank()) {
                    chapterEntries.filter { it.subSection == source.subSection }
                } else {
                    emptyList()
                }
            )
            CopyMode.DIVISION -> formatEntriesForCopy(chapterEntries)
        }
        if (body.isBlank()) return ""
        return "$body\n\n— ${book.titleSa} (${source.heading})"
    }

    fun isOverBudget(text: String): Boolean =
        text.isNotBlank() && maxOf(text.toByteArray(Charsets.UTF_8).size, text.length * 2) > MAX_CLIP_BYTES

    fun scopeLabels(mode: CopyMode, source: VerseEntry): Pair<String, String> = when (mode) {
        CopyMode.VISIBLE -> "दृश्यः पाठः" to "visible text"
        CopyMode.MANTRA -> "पूर्णः मन्त्रः" to "whole mantra"
        CopyMode.MANTRA_WITH_TEEKA -> "मन्त्रः + टीका" to "mantra + commentary"
        CopyMode.SECTION -> {
            val sa = innerSectionUnitSa(book.id, source.subSection)
            wholeSa(sa) to "whole " + innerSectionUnitEn(book.id, source.subSection)
        }
        CopyMode.DIVISION -> {
            val sa = book.divisionSingular()
            wholeSa(sa) to "whole " + divisionMenuUnitEn(sa)
        }
    }

    fun nextSmallerMode(mode: CopyMode, source: VerseEntry): CopyMode? = when (mode) {
        CopyMode.DIVISION -> if (source.subSection.isNotBlank()) CopyMode.SECTION else CopyMode.MANTRA_WITH_TEEKA
        CopyMode.SECTION -> CopyMode.MANTRA_WITH_TEEKA
        CopyMode.MANTRA_WITH_TEEKA -> CopyMode.MANTRA
        CopyMode.MANTRA -> CopyMode.VISIBLE
        CopyMode.VISIBLE -> null
    }

    fun textForMode(mode: CopyMode, source: VerseEntry, collapsed: Boolean): String =
        buildCopyText(mode, source, entries, collapsed)

    fun copyTextNow(text: String) {
        if (text.isBlank()) return
        val ok = runCatching { clipboard.setText(AnnotatedString(text)) }.isSuccess
        scope.launch {
            snackbarHostState.showSnackbar(
                t(lang, if (ok) "प्रतिलिपितम्" else "प्रतिलिपिः न जाता", if (ok) "Copied" else "Could not copy")
            )
        }
    }

    fun saveAsTxt(mode: CopyMode, source: VerseEntry, collapsed: Boolean) {
        val text = textForMode(mode, source, collapsed)
        if (text.isBlank()) return
        pendingSaveText = text
        val scopeEn = scopeLabels(mode, source).second
        saveTextLauncher.launch(
            (book.titleEn.ifBlank { book.id } + " - " + scopeEn + ".txt").replace('/', '-').replace(':', '-')
        )
    }

    fun requestCopy(mode: CopyMode, source: VerseEntry, collapsed: Boolean) {
        val text = textForMode(mode, source, collapsed)
        if (text.isBlank()) return
        if (!isOverBudget(text) && runCatching { clipboard.setText(AnnotatedString(text)) }.isSuccess) {
            scope.launch { snackbarHostState.showSnackbar(t(lang, "प्रतिलिपितम्", "Copied")) }
            return
        }
        var candidate = nextSmallerMode(mode, source)
        var fallbackText: String? = null
        var fallbackMode: CopyMode? = null
        while (candidate != null) {
            val t = textForMode(candidate, source, collapsed)
            if (t.isNotBlank() && !isOverBudget(t)) {
                fallbackText = t
                fallbackMode = candidate
                break
            }
            candidate = nextSmallerMode(candidate, source)
        }
        val (scopeSa, scopeEn) = scopeLabels(mode, source)
        val bytes = maxOf(text.toByteArray(Charsets.UTF_8).size, text.length * 2)
        val fb = fallbackMode?.let { scopeLabels(it, source) }
        oversizedCopy = OversizedCopy(
            fullText = text,
            scopeSa = scopeSa,
            scopeEn = scopeEn,
            sizeMb = "%.1f".format(bytes / 1_048_576.0),
            fallbackText = fallbackText,
            fallbackScopeSa = fb?.first ?: "",
            fallbackScopeEn = fb?.second ?: "",
            suggestedFileName = (book.titleEn.ifBlank { book.id } + " - " + scopeEn + ".txt")
                .replace('/', '-')
                .replace(':', '-')
        )
    }

    @Suppress("UNUSED_PARAMETER")
    fun jumpToEntryInChapter(
        chapNum: Int,
        entryId: String,
        highlightQuery: String? = null,
        layerId: String? = null
    ) {
        if (!highlightQuery.isNullOrBlank()) {
            activeHighlightQuery = highlightQuery.trim()
            // The words that were searched for are the line the page opens on,
            // and the tika they were found in is the one it shows.
            hitAnchor = HitAnchor(highlightQuery.trim(), layerId.orEmpty())
            hitAnchorEntryId = entryId
        } else {
            hitAnchor = null
            hitAnchorEntryId = null
        }
        collapsedEntries = collapsedEntries - entryId
        showResults = false
        showSearch = false
        // The global index is resolved in the pending-scroll effect, so the
        // target does not need to name its chapter.
        pendingScrollEntryId = entryId
    }


    LaunchedEffect(barsVisible, autoHideSeconds, chromeRevealTick, showSearch, showingResults, showSettingsSheet) {
        if (barsVisible && autoHideSeconds > 0 && !showSearch && !showingResults && !showSettingsSheet) {
            delay(autoHideSeconds * 1000L)
            barsVisible = false
        }
    }

    // MainActivity forwards volume-key presses here while a book is open and the
    // preference is enabled. Refreshed every recomposition so it never goes stale.
    SideEffect {
        onPageTurnHandlerChanged { forward ->
            advancePage(forward)
        }
    }
    DisposableEffect(Unit) {
        onDispose { onPageTurnHandlerChanged(null) }
    }

    val scrollProgress by remember(flatEntries) {
        derivedStateOf {
            if (flatEntries.isEmpty()) {
                0f
            } else {
                val visible = listState.layoutInfo.visibleItemsInfo
                val itemFraction = if (visible.isNotEmpty()) {
                    val itemSize = visible.first().size.coerceAtLeast(1)
                    listState.firstVisibleItemScrollOffset.toFloat() / itemSize
                } else {
                    0f
                }
                ((listState.firstVisibleItemIndex + itemFraction) / flatEntries.size).coerceIn(0f, 1f)
            }
        }
    }


    // Sideways device in the reader (Auto or Portrait setting; a system
    // rotation lock can still hold portrait in Auto): the circle toggles
    // a forced-landscape override until the grantha is left (MainActivity).
    @Composable
    fun RotateFlyoverButton(modifier: Modifier = Modifier) {
        // Hybrid: Auto rotates on sustained sideways alone (MainActivity
        // forces it, no button); the circle exists only under the explicit
        // Portrait lock, as consent to break it. Colours follow the reading
        // theme: dark glass on dark, warm/white glass on sepia/light.
        val showRotate = orientationLock == OrientationLock.PORTRAIT &&
            (deviceSideways != readerSensorOverride)
        val flyoverDark = when (readingTheme) {
            ReadingTheme.DARK -> true
            ReadingTheme.LIGHT, ReadingTheme.SEPIA -> false
            ReadingTheme.SYSTEM -> isSystemInDarkTheme()
        }
        val flyoverBg = when {
            flyoverDark -> Color.Black.copy(alpha = 0.45f)
            readingTheme == ReadingTheme.SEPIA -> Color(0xFFFFF3D6).copy(alpha = 0.55f)
            else -> Color.White.copy(alpha = 0.55f)
        }
        val flyoverIconTint = when {
            flyoverDark -> Color.White
            readingTheme == ReadingTheme.SEPIA -> Color(0xFF4A3510)
            else -> Color(0xFF222222)
        }
        Box(modifier = modifier) {
            AnimatedVisibility(
                visible = showRotate,
                enter = fadeIn(),
                exit = fadeOut()
            ) {
                Box(modifier = Modifier.fillMaxSize(), contentAlignment = Alignment.BottomEnd) {
                    Surface(
                        modifier = Modifier.padding(end = 16.dp, bottom = 64.dp)
                            .size(56.dp)
                            .clickable { onReaderSensorOverride(!readerSensorOverride) },
                        shape = CircleShape,
                        color = flyoverBg,
                        tonalElevation = 6.dp,
                        shadowElevation = 6.dp
                    ) {
                        Box(modifier = Modifier.fillMaxSize(), contentAlignment = Alignment.Center) {
                            Icon(
                                Icons.Default.ScreenRotation,
                                contentDescription = t(lang, "तिर्यक् कुरु", "Rotate"),
                                tint = flyoverIconTint
                            )
                        }
                    }
                }
            }
        }
    }

    @Composable
    fun ReaderScaffoldContent(modifier: Modifier = Modifier) {
        val openNavigator: () -> Unit = {
            if (useTwoPane) {
                showTabletToc = !showTabletToc
            } else {
                scope.launch { drawerState.open() }
            }
        }
        val subtitle = listOfNotNull(
            chapter?.titleSa?.takeIf { it.isNotBlank() },
            activeSubSection.takeIf { it.isNotBlank() }
        ).joinToString(" · ").ifBlank { book.titleSa }
        val sectionCounter = if (subSections.size > 1 && activeSubIdx >= 0) {
            "${localizedDigits(lang, activeSubIdx + 1)}/${localizedDigits(lang, subSections.size)}"
        } else {
            "${localizedDigits(lang, currentChapterNum)}/${localizedDigits(lang, book.chapters.size)}"
        }
        val progressLabel = if (activeSubSection.isNotBlank()) {
            activeSubSection
        } else {
            chapter?.titleSa ?: book.titleSa
        }

        val isLandscapeConfig =
            LocalConfiguration.current.orientation == Configuration.ORIENTATION_LANDSCAPE

        @Composable
        fun LayerChipsRow(compact: Boolean) {
            val chip: @Composable (Boolean, String, () -> Unit) -> Unit = { selected, label, onClick ->
                if (compact) {
                    SettingsCompactChip(label = label, selected = selected, onClick = onClick)
                } else {
                    AppFilterChip(selected = selected, onClick = onClick, label = { Text(label, maxLines = 1) })
                }
            }
            chip(showMoola, t(lang, "मूलम्", "Moola")) { showMoola = !showMoola }
            chip(
                showBhashya,
                t(lang, book.proseLabelSa.ifBlank { "भाष्यम्" }, "Bhashya")
            ) { showBhashya = !showBhashya }
            teekaOptions.forEach { opt ->
                val enabled = opt.id in enabledTeekas
                chip(enabled, opt.nameSa) {
                    enabledTeekas = if (enabled) enabledTeekas - opt.id else enabledTeekas + opt.id
                }
            }
        }


        Scaffold(
            modifier = modifier,
            containerColor = bgColor,
            snackbarHost = { SnackbarHost(snackbarHostState) },
            topBar = {
                AnimatedVisibility(visible = topBarVisible) {
                    // Same sizing rule as the library bar: the bundled serif
                    // is taller than the fixed bar and would clip this pair of
                    // lines at larger interface scales.
                    val barTitleStyle = MaterialTheme.typography.titleMedium.copy(
                        fontWeight = FontWeight.Bold
                    )
                    val barSubtitleStyle = MaterialTheme.typography.bodySmall.copy(fontSize = 13.sp)
                    TopAppBar(
                        expandedHeight = twoLineTopBarHeight(
                            title = book.titleSa,
                            titleStyle = barTitleStyle,
                            subtitle = subtitle,
                            subtitleStyle = barSubtitleStyle
                        ),
                        colors = TopAppBarDefaults.topAppBarColors(
                            containerColor = cardColor,
                            titleContentColor = textColor
                        ),
                        navigationIcon = {
                            IconButton(onClick = onBack) {
                                Icon(
                                    Icons.AutoMirrored.Filled.ArrowBack,
                                    contentDescription = t(lang, "प्रतिगच्छतु", "Back"),
                                    tint = textColor
                                )
                            }
                        },
                        title = {
                            Column(modifier = Modifier.clickable { openNavigator() }) {
                                Text(
                                    book.titleSa,
                                    style = barTitleStyle,
                                    maxLines = 1,
                                    overflow = TextOverflow.Ellipsis
                                )
                                Text(
                                    subtitle,
                                    style = barSubtitleStyle,
                                    color = accentColor,
                                    maxLines = 1,
                                    overflow = TextOverflow.Ellipsis
                                )
                            }
                        },
                        actions = {
                            if (isLandscapeConfig) {
                                Row(
                                    modifier = Modifier.weight(1f)
                                        .horizontalScroll(rememberScrollState()),
                                    horizontalArrangement = Arrangement.spacedBy(6.dp)
                                ) {
                                    LayerChipsRow(compact = true)
                                }
                            }
                            IconButton(onClick = { openNavigator() }) {
                                Icon(
                                    Icons.Default.Menu,
                                    contentDescription = t(lang, "विषयसूची", "Contents"),
                                    tint = textColor
                                )
                            }
                            IconButton(
                                onClick = {
                                    showSearch = true
                                    showResults = searchQuery.isNotBlank()
                                }
                            ) {
                                Icon(
                                    Icons.Default.Search,
                                    contentDescription = t(lang, "ग्रन्थे अन्वेषणम्", "Search in this text"),
                                    tint = textColor
                                )
                            }
                            Box {
                                IconButton(onClick = { showOverflowMenu = true }) {
                                    Icon(
                                        Icons.Default.MoreVert,
                                        contentDescription = t(lang, "अधिकम्", "More"),
                                        tint = textColor
                                    )
                                }
                                if (showOverflowMenu) {
                                    // The overflow is a tabbed panel, not a menu: one
                                    // concern per tab (Font / Color), each control
                                    // with room around it. The grantha stays visible
                                    // around the panel, so changes show live. Deep
                                    // settings stay in the sheet behind the ⚙ ghost.
                                    var overflowTab by remember { mutableStateOf(0) }
                                    val density = LocalDensity.current
                                    Popup(
                                        alignment = Alignment.TopEnd,
                                        offset = with(density) {
                                            IntOffset((-8).dp.roundToPx(), 52.dp.roundToPx())
                                        },
                                        onDismissRequest = { showOverflowMenu = false },
                                        properties = PopupProperties(focusable = true)
                                    ) {
                                        Surface(
                                            modifier = Modifier.width(328.dp).heightIn(max = 600.dp),
                                            shape = RoundedCornerShape(16.dp),
                                            color = MaterialTheme.colorScheme.surfaceContainerHigh,
                                            tonalElevation = 8.dp,
                                            shadowElevation = 8.dp
                                        ) {
                                            Column(
                                                modifier = Modifier
                                                    .verticalScroll(rememberScrollState())
                                                    .padding(horizontal = 18.dp, vertical = 10.dp)
                                            ) {
                                                Row(
                                                    modifier = Modifier.fillMaxWidth().padding(bottom = 10.dp),
                                                    verticalAlignment = Alignment.CenterVertically
                                                ) {
                                                    Text(
                                                        t(lang, "प्रदर्शनम्", "Display"),
                                                        style = MaterialTheme.typography.titleSmall,
                                                        fontWeight = FontWeight.Bold
                                                    )
                                                    Spacer(Modifier.weight(1f))
                                                    IconButton(
                                                        onClick = {
                                                            showOverflowMenu = false
                                                            showBookmarksSheet = true
                                                        }
                                                    ) {
                                                        Icon(
                                                            Icons.Default.BookmarkBorder,
                                                            contentDescription = t(lang, "चिह्नितानि", "Bookmarks")
                                                        )
                                                    }
                                                }
                                                Row(
                                                    modifier = Modifier.fillMaxWidth(),
                                                    horizontalArrangement = Arrangement.spacedBy(8.dp)
                                                ) {
                                                    listOf(
                                                        t(lang, "अक्षरम्", "Font"),
                                                        t(lang, "वर्णः", "Color")
                                                    ).forEachIndexed { idx, label ->
                                                        val selectedTab = overflowTab == idx
                                                        Box(
                                                            modifier = Modifier.weight(1f)
                                                                .clip(RoundedCornerShape(10.dp))
                                                                .background(
                                                                    if (selectedTab) {
                                                                        MaterialTheme.colorScheme.primary
                                                                    } else {
                                                                        MaterialTheme.colorScheme.surfaceVariant
                                                                    }
                                                                )
                                                                .clickable { overflowTab = idx }
                                                                .padding(vertical = 10.dp),
                                                            contentAlignment = Alignment.Center
                                                        ) {
                                                            Text(
                                                                label,
                                                                color = if (selectedTab) {
                                                                    MaterialTheme.colorScheme.onPrimary
                                                                } else {
                                                                    MaterialTheme.colorScheme.onSurfaceVariant
                                                                },
                                                                fontWeight = if (selectedTab) FontWeight.Bold else FontWeight.Normal
                                                            )
                                                        }
                                                    }
                                                }

                                                if (overflowTab == 0) {
                                                    SettingsSectionTitle(t(lang, "अक्षर-वंशः", "Typeface"))
                                                    Row(
                                                        modifier = Modifier.fillMaxWidth(),
                                                        horizontalArrangement = Arrangement.spacedBy(8.dp)
                                                    ) {
                                                        AppFilterChip(
                                                            selected = granthaFont,
                                                            onClick = { onGranthaFontChanged(true) },
                                                            label = { Text(t(lang, "ग्रन्थाक्षरम्", "Grantha serif")) }
                                                        )
                                                        AppFilterChip(
                                                            selected = !granthaFont,
                                                            onClick = { onGranthaFontChanged(false) },
                                                            label = { Text(t(lang, "यन्त्राक्षरम्", "Device face")) }
                                                        )
                                                    }
                                                    SettingLabelWithReset(
                                                        label = t(
                                                            lang,
                                                            "अक्षर-परिमाणम् : ${fontSize.toInt()}",
                                                            "Text size: ${fontSize.toInt()}"
                                                        ),
                                                        resetEnabled = abs(fontSize - DEFAULT_FONT_SIZE) > 0.01f,
                                                        resetDescription = t(
                                                            lang,
                                                            "अक्षर-परिमाणं १८ इति पुनःस्थापय",
                                                            "Reset text size to 18"
                                                        ),
                                                        onReset = { onFontSizeChanged(DEFAULT_FONT_SIZE) }
                                                    )
                                                    Slider(
                                                        value = fontSize,
                                                        onValueChange = onFontSizeChanged,
                                                        valueRange = 14f..28f
                                                    )
                                                    SettingLabelWithReset(
                                                        label = t(
                                                            lang,
                                                            "पङ्क्ति-अन्तरालः : ${"%.2f".format(lineSpacing)}",
                                                            "Line spacing: ${"%.2f".format(lineSpacing)}"
                                                        ),
                                                        resetEnabled = abs(lineSpacing - DEFAULT_LINE_SPACING) > 0.005f,
                                                        resetDescription = t(
                                                            lang,
                                                            "पङ्क्ति-अन्तरालं १.५५ इति पुनःस्थापय",
                                                            "Reset line spacing to 1.55"
                                                        ),
                                                        onReset = { onLineSpacingChanged(DEFAULT_LINE_SPACING) }
                                                    )
                                                    Slider(
                                                        value = lineSpacing,
                                                        onValueChange = onLineSpacingChanged,
                                                        valueRange = 1.3f..2.0f
                                                    )
                                                    Text(
                                                        t(
                                                            lang,
                                                            "अक्षर-विन्यासः : ${(uiScale * 100).toInt()}%",
                                                            "Interface text: ${(uiScale * 100).toInt()}%"
                                                        ),
                                                        style = MaterialTheme.typography.labelLarge,
                                                        modifier = Modifier.padding(top = 10.dp)
                                                    )
                                                    Row(
                                                        modifier = Modifier.fillMaxWidth()
                                                            .horizontalScroll(rememberScrollState()),
                                                        horizontalArrangement = Arrangement.spacedBy(8.dp)
                                                    ) {
                                                        listOf(1f, 1.1f, 1.2f).forEach { step ->
                                                            AppFilterChip(
                                                                selected = kotlin.math.abs(uiScale - step) < 0.01f,
                                                                onClick = { onUiScaleChanged(step) },
                                                                label = { Text("${(step * 100).toInt()}%") }
                                                            )
                                                        }
                                                    }
                                                } else {
                                                    SettingsSectionTitle(t(lang, "वर्ण-विन्यासः", "Display"))
                                                    Text(t(lang, "वर्णः", "Theme"), style = MaterialTheme.typography.labelLarge)
                                                    Row(
                                                        modifier = Modifier.fillMaxWidth()
                                                            .horizontalScroll(rememberScrollState()),
                                                        horizontalArrangement = Arrangement.spacedBy(8.dp)
                                                    ) {
                                                        ReadingTheme.entries.forEach { theme ->
                                                            AppFilterChip(
                                                                selected = readingTheme == theme,
                                                                onClick = { onThemeChanged(theme) },
                                                                label = { Text(themeLabel(lang, theme)) }
                                                            )
                                                        }
                                                    }
                                                    if (readingTheme == ReadingTheme.SEPIA) {
                                                        SettingLabelWithReset(
                                                            label = t(
                                                                lang,
                                                                "पत्र-च्छाया : ${(sepiaWarmth * 100).toInt()}%",
                                                                "Sepia warmth: ${(sepiaWarmth * 100).toInt()}%"
                                                            ),
                                                            resetEnabled = abs(sepiaWarmth - DEFAULT_SEPIA_WARMTH) > 0.001f,
                                                            resetDescription = t(
                                                                lang,
                                                                "पत्र-च्छायां १५% इति पुनःस्थापय",
                                                                "Reset sepia warmth to 15%"
                                                            ),
                                                            onReset = { onSepiaWarmthChanged(DEFAULT_SEPIA_WARMTH) }
                                                        )
                                                        Slider(
                                                            value = sepiaWarmth,
                                                            onValueChange = onSepiaWarmthChanged,
                                                            valueRange = 0f..1f
                                                        )
                                                    }
                                                    if (brightness >= 0f) {
                                                        Text(
                                                            t(
                                                                lang,
                                                                "दीप्तिः : ${(brightness * 100).toInt()}%",
                                                                "Brightness: ${(brightness * 100).toInt()}%"
                                                            ),
                                                            style = MaterialTheme.typography.labelLarge,
                                                            modifier = Modifier.padding(top = 10.dp)
                                                        )
                                                        Slider(
                                                            value = brightness.coerceIn(0.05f, 1f),
                                                            onValueChange = onBrightnessChanged,
                                                            valueRange = 0.05f..1f
                                                        )
                                                    }
                                                    SettingsSwitchRow(
                                                        label = t(lang, "व्यवस्था-दीप्तिः", "System brightness"),
                                                        checked = brightness < 0f,
                                                        onCheckedChange = { useSystem ->
                                                            onBrightnessChanged(if (useSystem) -1f else 0.15f)
                                                        }
                                                    )
                                                    if (splitColumns) {
                                                        SettingsSwitchRow(
                                                            label = t(lang, "पार्श्वे दृश्यम्", "Side-by-side commentaries"),
                                                            checked = sideBySide,
                                                            onCheckedChange = { sideBySide = it }
                                                        )
                                                    }
                                                }

                                                Row(
                                                    modifier = Modifier.fillMaxWidth().padding(top = 10.dp),
                                                    horizontalArrangement = Arrangement.End
                                                ) {
                                                    TextButton(
                                                        onClick = {
                                                            showOverflowMenu = false
                                                            showSettingsSheet = true
                                                        }
                                                    ) {
                                                        Icon(
                                                            Icons.Default.Settings,
                                                            contentDescription = null,
                                                            modifier = Modifier.size(16.dp)
                                                        )
                                                        Spacer(Modifier.width(6.dp))
                                                        Text(t(lang, "पठन-विन्यासः", "Reading settings"))
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    )
                }
            },
            bottomBar = {
                AnimatedVisibility(
                    visible = barsVisible && !showingResults && entries.isNotEmpty()
                ) {
                    Surface(color = cardColor, tonalElevation = 4.dp) {
                        Column(modifier = Modifier.fillMaxWidth()) {
                            LinearProgressIndicator(
                                progress = { scrollProgress },
                                modifier = Modifier
                                    .fillMaxWidth()
                                    .height(2.dp),
                                color = accentColor,
                                trackColor = accentColor.copy(alpha = 0.15f)
                            )
                            Row(
                                modifier = Modifier
                                    .fillMaxWidth()
                                    .padding(horizontal = 2.dp, vertical = 2.dp),
                                verticalAlignment = Alignment.CenterVertically
                            ) {
                                IconButton(
                                    onClick = { advancePage(false) },
                                    enabled = canPageBackward
                                ) {
                                    Icon(
                                        Icons.AutoMirrored.Filled.KeyboardArrowLeft,
                                        contentDescription = t(lang, "पूर्वः पृष्ठम्", "Previous page"),
                                        tint = accentColor
                                    )
                                }
                                Row(
                                    modifier = Modifier
                                        .weight(1f)
                                        .clip(RoundedCornerShape(8.dp))
                                        .clickable { openNavigator() }
                                        .padding(horizontal = 6.dp, vertical = 4.dp),
                                    horizontalArrangement = Arrangement.Center,
                                    verticalAlignment = Alignment.CenterVertically
                                ) {
                                    Text(
                                        progressLabel,
                                        style = MaterialTheme.typography.labelSmall,
                                        color = textColor.copy(alpha = 0.75f),
                                        maxLines = 1,
                                        overflow = TextOverflow.Ellipsis,
                                        modifier = Modifier.weight(1f, fill = false)
                                    )
                                    Text(
                                        " · ",
                                        style = MaterialTheme.typography.labelSmall,
                                        color = textColor.copy(alpha = 0.75f)
                                    )
                                    Text(
                                        sectionCounter,
                                        style = MaterialTheme.typography.labelSmall,
                                        color = accentColor,
                                        fontWeight = FontWeight.Bold,
                                        maxLines = 1
                                    )
                                }
                                        .weight(1f)
                                        .clip(RoundedCornerShape(8.dp))
                                        .clickable { openNavigator() }
                                        .padding(horizontal = 6.dp, vertical = 4.dp),
                                    horizontalAlignment = Alignment.CenterHorizontally
                                ) {
                                    Text(
                                        progressLabel,
                                        style = MaterialTheme.typography.labelSmall,
                                        color = textColor.copy(alpha = 0.75f),
                                        maxLines = 1,
                                        overflow = TextOverflow.Ellipsis
                                    )
                                    Text(
                                        sectionCounter,
                                        style = MaterialTheme.typography.labelSmall,
                                        color = accentColor,
                                        fontWeight = FontWeight.Bold,
                                        maxLines = 1
                                    )
                                }
                                IconButton(
                                    onClick = { advancePage(true) },
                                    enabled = canPageForward
                                ) {
                                    Icon(
                                        Icons.AutoMirrored.Filled.KeyboardArrowRight,
                                        contentDescription = t(lang, "अग्रिमः पृष्ठम्", "Next page"),
                                        tint = accentColor
                                    )
                                }
                                Box {
                                    IconButton(onClick = { showJumpMenu = true }) {
                                        Icon(
                                            Icons.Default.MoreVert,
                                            contentDescription = t(lang, "सञ्चरणम्", "Jump"),
                                            tint = textColor
                                        )
                                    }
                                    DropdownMenu(
                                        expanded = showJumpMenu,
                                        onDismissRequest = { showJumpMenu = false }
                                    ) {
                                        val sectionSa = innerSectionUnitSa(book.id, activeSubSection)
                                        val sectionEn = innerSectionUnitEn(book.id, activeSubSection)
                                        DropdownMenuItem(
                                            text = { Text(t(lang, "विषयसूची", "Contents")) },
                                            onClick = {
                                                showJumpMenu = false
                                                openNavigator()
                                            }
                                        )
                                        HorizontalDivider()
                                        DropdownMenuItem(
                                            text = { Text(t(lang, "पूर्वः पृष्ठम्", "Previous page")) },
                                            onClick = {
                                                showJumpMenu = false
                                                advancePage(false)
                                            }
                                        )
                                        DropdownMenuItem(
                                            text = { Text(t(lang, "अग्रिमः पृष्ठम्", "Next page")) },
                                            onClick = {
                                                showJumpMenu = false
                                                advancePage(true)
                                            }
                                        )
                                        if (subSections.size > 1) {
                                            DropdownMenuItem(
                                                text = { Text(t(lang, "पूर्वः $sectionSa", "Previous $sectionEn")) },
                                                onClick = {
                                                    showJumpMenu = false
                                                    jumpToSubSection(false)
                                                }
                                            )
                                            DropdownMenuItem(
                                                text = { Text(t(lang, "अग्रिमः $sectionSa", "Next $sectionEn")) },
                                                onClick = {
                                                    showJumpMenu = false
                                                    jumpToSubSection(true)
                                                }
                                            )
                                        }
                                        DropdownMenuItem(
                                            text = {
                                                Text(
                                                    t(
                                                        lang,
                                                        "पूर्वः ${book.divisionSingular()}",
                                                        "Previous ${divisionMenuUnitEn(book.divisionSingular())}"
                                                    )
                                                )
                                            },
                                            onClick = {
                                                showJumpMenu = false
                                                jumpToChapter(false)
                                            }
                                        )
                                        DropdownMenuItem(
                                            text = {
                                                Text(
                                                    t(
                                                        lang,
                                                        "अग्रिमः ${book.divisionSingular()}",
                                                        "Next ${divisionMenuUnitEn(book.divisionSingular())}"
                                                    )
                                                )
                                            },
                                            onClick = {
                                                showJumpMenu = false
                                                jumpToChapter(true)
                                            }
                                        )
                                    }
                                }
                            }
                        }
                    }
                }
            }
        ) { padding ->
        Column(
            modifier = Modifier
                .fillMaxSize()
                .padding(padding)
        ) {
            // Layer toggles are the control actually reached for while reading,
            // so they sit under the bar instead of inside the settings sheet.
            // In landscape they move into the top bar (see actions above) to
            // give the page the height back.
            if (topBarVisible && !showSearch && !showingResults && !isLandscapeConfig) {
                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .horizontalScroll(rememberScrollState())
                        .padding(horizontal = 12.dp, vertical = 4.dp),
                    horizontalArrangement = Arrangement.spacedBy(8.dp)
                ) {
                    LayerChipsRow(compact = false)
                }
            }
            if (showSearch) {
                OutlinedTextField(
                    value = searchQuery,
                    onValueChange = {
                        searchQuery = it
                        showResults = it.isNotBlank()
                    },
                    modifier = Modifier
                        .fillMaxWidth()
                        .padding(horizontal = 12.dp, vertical = 6.dp),
                    placeholder = { Text(t(lang, "ग्रन्थे अन्वेषणम्...", "Search in this text…")) },
                    trailingIcon = {
                        if (searchQuery.isNotEmpty()) {
                            IconButton(onClick = { searchQuery = "" }) {
                                Icon(Icons.Default.Close, contentDescription = "Clear search")
                            }
                        }
                    },
                    singleLine = true
                )
            }

            if (activeHighlightQuery.isNotBlank() && !showingResults) {
                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .padding(horizontal = 12.dp, vertical = 2.dp),
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    InputChip(
                        selected = true,
                        onClick = { activeHighlightQuery = "" },
                        label = { Text(t(lang, "दीपनम् : $activeHighlightQuery", "Highlight: $activeHighlightQuery"), maxLines = 1) },
                        trailingIcon = {
                            Icon(
                                Icons.Default.Close,
                                contentDescription = "Clear highlight",
                                modifier = Modifier.size(16.dp)
                            )
                        }
                    )
                }
            }

            if (showingResults) {
                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .horizontalScroll(rememberScrollState())
                        .padding(horizontal = 12.dp, vertical = 2.dp),
                    horizontalArrangement = Arrangement.spacedBy(8.dp),
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    AppFilterChip(
                        selected = !searchAllGranthas,
                        onClick = { searchAllGranthas = false },
                        label = { Text(t(lang, "अस्मिन् ग्रन्थे", "This text")) }
                    )
                    if (onSearchAll != null) {
                        AppFilterChip(
                            selected = searchAllGranthas,
                            onClick = { searchAllGranthas = true },
                            label = { Text(t(lang, "सर्वे ग्रन्थाः", "All texts")) }
                        )
                    }
                }
                val verses = if (searchAllGranthas) otherVerses else bookVerses
                val matches = if (searchAllGranthas) otherMatches else bookMatches
                Text(
                    text = if (searchAllGranthas) {
                        t(
                            lang,
                            "$matches उद्धरणानि प्रदर्शितानि · $verses मन्त्रेषु · ${otherSearch.size} ग्रन्थेषु",
                            "$matches matches shown · $verses verses · ${otherSearch.size} texts"
                        )
                    } else {
                        t(
                            lang,
                            "$matches उद्धरणानि · $verses मन्त्रेषु · ${book.titleSa}",
                            "$matches matches · $verses verses · ${book.titleEn}"
                        )
                    },
                    style = MaterialTheme.typography.bodySmall.copy(fontSize = 13.sp),
                    color = accentColor,
                    modifier = Modifier.padding(horizontal = 16.dp, vertical = 4.dp)
                )
                if (searchAllGranthas) {
                    Text(
                        text = t(
                            lang,
                            "प्रत्येकग्रन्थस्य फलानि सीमितानि सन्ति। सर्वफलानि द्रष्टुं तस्मिन् ग्रन्थे अन्वेषणं करोतु।",
                            "Results are limited for each text. Search within a text to see all its matches."
                        ),
                        style = MaterialTheme.typography.bodySmall,
                        color = textColor.copy(alpha = 0.75f),
                        modifier = Modifier.padding(horizontal = 16.dp, vertical = 4.dp)
                    )
                }
                if (isSearchingOther) {
                    LinearProgressIndicator(
                        modifier = Modifier
                            .fillMaxWidth()
                            .padding(horizontal = 16.dp)
                            .height(2.dp),
                        color = accentColor,
                        trackColor = accentColor.copy(alpha = 0.15f)
                    )
                }
                LazyColumn(
                    contentPadding = PaddingValues(12.dp),
                    verticalArrangement = Arrangement.spacedBy(8.dp),
                    modifier = Modifier.fillMaxSize()
                ) {
                    if (searchAllGranthas) {
                        for (group in otherSearch) {
                            item(key = "grantha_${group.item.id}") {
                                Text(
                                    text = group.item.titleSa,
                                    style = MaterialTheme.typography.titleSmall,
                                    fontWeight = FontWeight.Bold,
                                    color = accentColor,
                                    modifier = Modifier.padding(start = 4.dp, top = 6.dp, bottom = 2.dp)
                                )
                            }
                            items(
                                group.verses,
                                key = { "${group.item.id}_${it.chapterNumber}_${it.entry.id}" }
                            ) { verse ->
                                SearchVerseCard(
                                    verse = verse,
                                    bookTitleSa = "",
                                    query = settledQuery,
                                    cardColor = cardColor,
                                    accentColor = accentColor,
                                    textColor = textColor,
                                    onClick = {
                                        val open = onOpenBook
                                        if (group.item.id == book.id || open == null) {
                                            enabledTeekas = enabledTeekas +
                                                verse.matches.mapNotNull { m ->
                                                    m.layerId.takeIf { it.isNotBlank() }
                                                }
                                            val found = verse.matches
                                                .firstOrNull { it.layerId.isNotBlank() }
                                                ?: verse.matches.firstOrNull()
                                            foundSnippet = found?.snippet
                                            foundSnippetLayer = found?.layerSa
                                            foundSnippetEntryId = verse.entry.id
                                            jumpToEntryInChapter(
                                                chapNum = verse.chapterNumber,
                                                entryId = verse.entry.id,
                                                highlightQuery = searchQuery,
                                                layerId = verse.matches.firstOrNull {
                                                    it.layerId.isNotBlank()
                                                }?.layerId
                                            )
                                        } else {
                                            // Another grantha: close the answer
                                            // so the verse it names is what
                                            // comes up.
                                            showResults = false
                                            showSearch = false
                                            activeHighlightQuery = searchQuery
                                            open(
                                                group.item,
                                                verse.chapterNumber,
                                                verse.entry.id,
                                                searchQuery,
                                                verse.matches.firstOrNull {
                                                    it.layerId.isNotBlank()
                                                }?.layerId
                                            )
                                        }
                                    }
                                )
                            }
                        }
                    } else {
                        items(bookSearch, key = { "${it.chapterNumber}_${it.entry.id}" }) { verse ->
                            SearchVerseCard(
                                verse = verse,
                                bookTitleSa = "",
                                query = settledQuery,
                                cardColor = cardColor,
                                accentColor = accentColor,
                                textColor = textColor,
                                onClick = {
                                    // The text may sit in a ṭīkā that is off;
                                    // switch on every ṭīkā the verse matched.
                                    enabledTeekas = enabledTeekas +
                                        verse.matches.mapNotNull { m ->
                                            m.layerId.takeIf { it.isNotBlank() }
                                        }
                                    val found = verse.matches
                                        .firstOrNull { it.layerId.isNotBlank() }
                                        ?: verse.matches.firstOrNull()
                                    foundSnippet = found?.snippet
                                    foundSnippetLayer = found?.layerSa
                                    foundSnippetEntryId = verse.entry.id
                                    jumpToEntryInChapter(
                                        chapNum = verse.chapterNumber,
                                        entryId = verse.entry.id,
                                        highlightQuery = searchQuery,
                                        layerId = verse.matches.firstOrNull {
                                            it.layerId.isNotBlank()
                                        }?.layerId
                                    )
                                }
                            )
                        }
                    }
                }
            } else {
                val maxCardWidth = when {
                    useTwoPane && sideBySide -> 1040.dp
                    isTablet -> 780.dp
                    else -> 2000.dp
                }
                // Tap zones. Kept in a rememberUpdatedState so the pointer loop
                // always sees the latest navigation/chrome state.
                val onTapZone by rememberUpdatedState<(Float, Float) -> Unit> { x, width ->
                    when {
                        tapZonesEnabled && x < width * 0.25f -> advancePage(false)
                        tapZonesEnabled && x > width * 0.75f -> advancePage(true)
                        x >= width * 0.25f && x <= width * 0.75f -> {
                            barsVisible = !barsVisible
                            chromeRevealTick++
                        }
                        else -> Unit
                    }
                }
                Box(
                    modifier = Modifier
                        .fillMaxSize()
                        .pointerInput(Unit) {
                            awaitEachGesture {
                                val down = awaitFirstDown(requireUnconsumed = true)
                                var change = down
                                var consumed = down.isConsumed
                                var moved = 0f
                                while (!consumed) {
                                    val event = awaitPointerEvent()
                                    val next = event.changes.firstOrNull { it.id == down.id } ?: break
                                    change = next
                                    moved += (next.position - next.previousPosition).getDistance()
                                    if (next.isConsumed || moved > viewConfiguration.touchSlop) {
                                        consumed = true
                                    }
                                    if (!next.pressed) break
                                }
                                if (!consumed && !change.pressed) {
                                    onTapZone(change.position.x, size.width.toFloat())
                                }
                            }
                        },
                    contentAlignment = Alignment.TopCenter
                ) {
                    LazyColumn(
                        state = listState,
                        contentPadding = PaddingValues(12.dp),
                        verticalArrangement = Arrangement.spacedBy(12.dp),
                        modifier = Modifier
                            .widthIn(max = maxCardWidth)
                            .fillMaxSize()
                            // Where the page stands, so the line a hit names can
                            // be brought to the middle of it.
                            .onGloballyPositioned { coords ->
                                pageTopWindow = coords.positionInWindow().y
                                pageHeight = coords.size.height.toFloat()
                            }
                    ) {
                        itemsIndexed(flatEntries, key = { _, fe -> fe.entry.id }) { index, fe ->
                            val entry = fe.entry
                            val itemChapter = fe.chapterNumber
                            val isBookmarked = bookmarks.any {
                                it.bookId == book.id && it.chapterNumber == itemChapter && it.entryId == entry.id
                            }
                            val isCollapsed = entry.id in collapsedEntries

                            // Arrows appear only where a jump would go somewhere.
                            val adhPos = adhikaranaStarts.binarySearch(index)
                                .let { if (it >= 0) it else -(it + 1) - 1 }
                            val hasPrevAdh = adhPos > 0
                            val hasNextAdh = adhikaranaStarts.getOrNull(adhPos + 1) != null

                            // Chapter header row, rendered only at the first entry
                            // of each chapter.
                            if (index == 0 || flatEntries[index - 1].chapterNumber != itemChapter) {
                                val headerChapter = book.chapters.find { it.number == itemChapter }
                                val divisionEn = if (lang == UiLanguage.EN) {
                                    book.divisionSingularEn()
                                } else {
                                    book.divisionSingular()
                                }
                                Column(
                                    modifier = Modifier
                                        .fillMaxWidth()
                                        .padding(top = if (index == 0) 0.dp else 6.dp, bottom = 2.dp)
                                ) {
                                    Text(
                                        text = "${localizedDigits(lang, itemChapter)}. ${headerChapter?.titleSa.orEmpty()}",
                                        style = MaterialTheme.typography.titleMedium,
                                        fontWeight = FontWeight.Bold,
                                        color = accentColor
                                    )
                                    Text(
                                        text = "$divisionEn ${localizedDigits(lang, itemChapter)}",
                                        style = MaterialTheme.typography.labelMedium,
                                        color = textColor.copy(alpha = 0.7f)
                                    )
                                }
                            }

                            Box(
                                modifier = if (entry.id == hitAnchorEntryId) {
                                    Modifier.onGloballyPositioned { coords ->
                                        verseTopWindow = coords.positionInWindow().y
                                    }
                                } else {
                                    Modifier
                                }
                            ) {
                            VerseBlock(
                                entry = entry,
                                proseLabelSa = book.proseLabelSa.ifBlank { "श्रीशाङ्करभाष्यम्" },
                                scriptureFamily = pageFamily,
                                teekaOptions = teekaOptions,
                                enabledTeekas = enabledTeekas,
                                showMoola = showMoola,
                                showBhashya = showBhashya,
                                sideBySide = splitColumns && sideBySide,
                                foundSnippet = if (entry.id == foundSnippetEntryId) foundSnippet else null,
                                foundSnippetLayer = if (entry.id == foundSnippetEntryId) foundSnippetLayer else null,
                                hitAnchor = hitAnchor.takeIf { entry.id == hitAnchorEntryId },
                                onJumpToHit = { hitJumpTick += 1 },
                                splitFraction = splitFraction,
                                onSplitFractionChanged = { splitFraction = it },
                                isCollapsed = isCollapsed,
                                highlightQuery = activeHighlightQuery,
                                fontSize = fontSize,
                                lineSpacing = lineSpacing,
                                textColor = textColor,
                                accentColor = accentColor,
                                isBookmarked = isBookmarked,
                                hapticsEnabled = hapticsEnabled,
                                sectionUnitSa = if (entry.subSection.isNotBlank()) {
                                    innerSectionUnitSa(book.id, entry.subSection)
                                } else {
                                    null
                                },
                                sectionUnitEn = if (entry.subSection.isNotBlank()) {
                                    innerSectionUnitEn(book.id, entry.subSection)
                                } else {
                                    null
                                },
                                divisionUnitSa = book.divisionSingular(),
                                divisionUnitEn = divisionMenuUnitEn(book.divisionSingular()),
                                hasPrevAdhikarana = hasPrevAdh,
                                hasNextAdhikarana = hasNextAdh,
                                hasPrevVerse = index > 0,
                                hasNextVerse = index < flatEntries.lastIndex,
                                onJumpPrevAdhikarana = { jumpToPrevAdhikaranam(index) },
                                onJumpNextAdhikarana = { jumpToNextAdhikaranam(index) },
                                onJumpPrevVerse = { jumpToPrevVerse(index) },
                                onJumpNextVerse = { jumpToNextVerse(index) },
                                onToggleCollapse = {
                                    collapsedEntries = if (isCollapsed) {
                                        collapsedEntries - entry.id
                                    } else {
                                        collapsedEntries + entry.id
                                    }
                                },
                                onCopy = { mode -> requestCopy(mode, entry, isCollapsed) },
                                onSave = { mode -> saveAsTxt(mode, entry, isCollapsed) },
                                onToggleBookmark = {
                                    onToggleBookmark(
                                        BookmarkItem(
                                            bookId = book.id,
                                            bookTitleSa = book.titleSa,
                                            chapterNumber = itemChapter,
                                            entryId = entry.id,
                                            heading = entry.heading,
                                            preview = entry.moola.ifBlank { entry.bhashya }.take(120)
                                        )
                                    )
                                }
                            )
                            }
                        }
                    }
                }
            }
        }
    }
    } // end ReaderScaffoldContent

    if (useTwoPane) {
        Row(modifier = Modifier.fillMaxSize()) {
            if (showTabletToc) {
                Surface(
                    color = cardColor,
                    contentColor = textColor,
                    modifier = Modifier
                        .width(275.dp)
                        .fillMaxHeight()
                ) {
                    NavigatorContent(
                        book = book,
                        currentChapterNum = currentChapterNum,
                        accentColor = accentColor,
                        activeSubSection = visibleFlat?.entry?.subSection,
                        activeEntryId = visibleFlat?.entry?.id,
                        onSelectEntry = { chapNum, entryId ->
                            jumpToEntryInChapter(chapNum, entryId)
                        }
                    )
                }
                VerticalDivider()
            }
            Box(modifier = Modifier.weight(1f).fillMaxHeight()) {
                ReaderScaffoldContent(modifier = Modifier.fillMaxSize())
                RotateFlyoverButton(modifier = Modifier.fillMaxSize())
            }
        }
    } else {
        ModalNavigationDrawer(
            drawerState = drawerState,
            drawerContent = {
                NavigatorDrawerSheet(
                    book = book,
                    currentChapterNum = currentChapterNum,
                    cardColor = cardColor,
                    textColor = textColor,
                    accentColor = accentColor,
                    activeSubSection = visibleFlat?.entry?.subSection,
                    activeEntryId = visibleFlat?.entry?.id,
                    onSelectEntry = { chapNum, entryId ->
                        jumpToEntryInChapter(chapNum, entryId)
                        scope.launch { drawerState.close() }
                    }
                )
            }
        ) {
            Box(modifier = Modifier.fillMaxSize()) {
                ReaderScaffoldContent(modifier = Modifier.fillMaxSize())
                RotateFlyoverButton(modifier = Modifier.fillMaxSize())
            }
        }
    }

    if (showSettingsSheet) {
        ReadingSettingsSheet(
            scriptureFamily = pageFamily,
            granthaFont = granthaFont,
            onGranthaFontChanged = onGranthaFontChanged,
            lang = lang,
            uiLanguage = uiLanguage,
            onUiLanguageChanged = onUiLanguageChanged,
            uiScale = uiScale,
            onUiScaleChanged = onUiScaleChanged,
            readingTheme = readingTheme,
            onThemeChanged = onThemeChanged,
            sepiaWarmth = sepiaWarmth,
            onSepiaWarmthChanged = onSepiaWarmthChanged,
            fontSize = fontSize,
            onFontSizeChanged = onFontSizeChanged,
            lineSpacing = lineSpacing,
            onLineSpacingChanged = onLineSpacingChanged,
            tapZonesEnabled = tapZonesEnabled,
            onTapZonesEnabledChanged = onTapZonesEnabledChanged,
            hapticsEnabled = hapticsEnabled,
            onHapticsEnabledChanged = onHapticsEnabledChanged,
            pageAnimationEnabled = pageAnimationEnabled,
            onPageAnimationEnabledChanged = onPageAnimationEnabledChanged,
            volumeKeysEnabled = volumeKeysEnabled,
            onVolumeKeysEnabledChanged = onVolumeKeysEnabledChanged,
            keepScreenOn = keepScreenOn,
            onKeepScreenOnChanged = onKeepScreenOnChanged,
            hideTopBar = hideTopBar,
            onHideTopBarChanged = onHideTopBarChanged,
            landscapeHideTopBar = landscapeHideTopBar,
            onLandscapeHideTopBarChanged = onLandscapeHideTopBarChanged,
            autoHideSeconds = autoHideSeconds,
            onAutoHideSecondsChanged = onAutoHideSecondsChanged,
            orientationLock = orientationLock,
            onOrientationLockChanged = onOrientationLockChanged,
            brightness = brightness,
            onBrightnessChanged = onBrightnessChanged,
            onDismiss = { showSettingsSheet = false }
        )
    }

    oversizedCopy?.let { oc ->
        AlertDialog(
            onDismissRequest = { oversizedCopy = null },
            title = { Text(t(lang, "प्रतिलिप्यै अतिविशालम्", "Too large to copy")) },
            text = {
                Text(
                    t(
                        lang,
                        "एतत् ${oc.scopeSa} ≈ ${oc.sizeMb} MB; Android-प्रतिलिपिः ≈ १ MB। लघुतरं भागं प्रतिलिपिं कुरुत वा फ़ाइल रूपेण रक्षतु।",
                        "This ${oc.scopeEn} is about ${oc.sizeMb} MB. Android's clipboard holds about 1 MB. Copy a smaller scope, or save it as a text file."
                    )
                )
            },
            confirmButton = {
                if (oc.fallbackText != null) {
                    TextButton(
                        onClick = {
                            val text = oc.fallbackText
                            oversizedCopy = null
                            if (text != null) copyTextNow(text)
                        }
                    ) {
                        Text(t(lang, "लघुतरं भागं प्रतिलिपि (${oc.fallbackScopeSa})", "Copy smaller scope (${oc.fallbackScopeEn})"))
                    }
                }
            },
            dismissButton = {
                Row {
                    TextButton(
                        onClick = {
                            pendingSaveText = oc.fullText
                            saveTextLauncher.launch(oc.suggestedFileName)
                            oversizedCopy = null
                        }
                    ) {
                        Text(t(lang, "फ़ाइल रूपेण रक्षतु…", "Save as .txt…"))
                    }
                    TextButton(onClick = { oversizedCopy = null }) {
                        Text(t(lang, "निरस्तम्", "Cancel"))
                    }
                }
            }
        )
    }

    if (showBookmarksSheet) {
        ReaderBookmarksSheet(
            lang = lang,
            bookmarks = bookBookmarks,
            cardColor = cardColor,
            textColor = textColor,
            accentColor = accentColor,
            onSelect = { bm ->
                showBookmarksSheet = false
                jumpToEntryInChapter(bm.chapterNumber, bm.entryId)
            },
            onDismiss = { showBookmarksSheet = false }
        )
    }
}

@OptIn(ExperimentalMaterial3Api::class)
@Composable
private fun ReaderBookmarksSheet(
    lang: UiLanguage,
    bookmarks: List<BookmarkItem>,
    cardColor: Color,
    textColor: Color,
    accentColor: Color,
    onSelect: (BookmarkItem) -> Unit,
    onDismiss: () -> Unit
) {
    ModalBottomSheet(
        onDismissRequest = onDismiss,
        containerColor = cardColor,
        contentColor = textColor,
        // Half expanded left a dim band across the page, so it opens whole.
        sheetState = rememberModalBottomSheetState(skipPartiallyExpanded = true),
        // No scrim: it turned the sepia app bar behind the sheet grey.
        scrimColor = Color.Transparent
    ) {
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .padding(horizontal = 20.dp, vertical = 4.dp)
        ) {
            Text(
                text = t(lang, "चिह्नितानि", "Bookmarks"),
                style = MaterialTheme.typography.titleMedium,
                fontWeight = FontWeight.Bold
            )
            Spacer(Modifier.height(10.dp))
            if (bookmarks.isEmpty()) {
                Text(
                    text = t(
                        lang,
                        "अस्मिन् ग्रन्थे अद्यापि किमपि चिह्नितं नास्ति।",
                        "No bookmarks in this text yet."
                    ),
                    style = MaterialTheme.typography.bodyMedium,
                    color = textColor.copy(alpha = 0.75f)
                )
                Spacer(Modifier.height(24.dp))
            } else {
                LazyColumn(
                    modifier = Modifier
                        .fillMaxWidth()
                        .heightIn(max = 460.dp),
                    verticalArrangement = Arrangement.spacedBy(8.dp)
                ) {
                    items(bookmarks, key = { "${it.chapterNumber}_${it.entryId}" }) { bm ->
                        OutlinedCard(
                            colors = CardDefaults.outlinedCardColors(
                                containerColor = Color.Transparent,
                                contentColor = textColor
                            ),
                            modifier = Modifier
                                .fillMaxWidth()
                                .clickable { onSelect(bm) }
                        ) {
                            Column(modifier = Modifier.padding(12.dp)) {
                                Text(
                                    text = listOf(bm.bookTitleSa, bm.heading)
                                        .filter { it.isNotBlank() }
                                        .joinToString(" • "),
                                    style = MaterialTheme.typography.labelLarge,
                                    color = accentColor,
                                    fontWeight = FontWeight.Bold
                                )
                                if (bm.preview.isNotBlank()) {
                                    Spacer(Modifier.height(4.dp))
                                    Text(
                                        text = bm.preview,
                                        style = MaterialTheme.typography.bodySmall,
                                        color = textColor.copy(alpha = 0.85f),
                                        maxLines = 2,
                                        overflow = TextOverflow.Ellipsis
                                    )
                                }
                            }
                        }
                    }
                }
            Spacer(Modifier.height(20.dp))
            }
        }
    }
}

@Composable
private fun NavigatorDrawerSheet(
    book: ScriptureBook,
    currentChapterNum: Int,
    cardColor: Color,
    textColor: Color,
    accentColor: Color,
    activeSubSection: String? = null,
    activeEntryId: String? = null,
    onSelectEntry: (chapterNum: Int, entryId: String) -> Unit
) {
    ModalDrawerSheet(
        drawerContainerColor = cardColor,
        drawerContentColor = textColor,
        modifier = Modifier.widthIn(max = 340.dp)
    ) {
        NavigatorContent(
            book = book,
            currentChapterNum = currentChapterNum,
            accentColor = accentColor,
            activeSubSection = activeSubSection,
            activeEntryId = activeEntryId,
            onSelectEntry = onSelectEntry
        )
    }
}

@Composable
private fun NavigatorContent(
    book: ScriptureBook,
    currentChapterNum: Int,
    accentColor: Color,
    activeSubSection: String? = null,
    activeEntryId: String? = null,
    onSelectEntry: (chapterNum: Int, entryId: String) -> Unit
) {
    val lang = LocalUiLanguage.current
    var navChapterNum by remember(currentChapterNum) { mutableIntStateOf(currentChapterNum) }

    val navChapter = book.chapters.find { it.number == navChapterNum } ?: book.chapters.firstOrNull()
    val subSections = remember(navChapter) {
        navChapter?.entries
            ?.mapNotNull { it.subSection.takeIf { sub -> sub.isNotBlank() } }
            ?.distinct()
            ?: emptyList()
    }
    var navSubSection by remember(navChapterNum) {
        mutableStateOf(
            if (currentChapterNum == navChapterNum && !activeSubSection.isNullOrBlank()) activeSubSection
            else subSections.firstOrNull().orEmpty()
        )
    }

    val chapterLetter = PaneLabels.letter(book.divisionSingular())
    val sectionLetter = if (subSections.size > 1) PaneLabels.sectionLetter(subSections, book.id) else null
    val entries = navChapter?.entries ?: emptyList()
    val sectionEntries = entries.filter { it.subSection == navSubSection }
    // The section's own opening is the section's box above, not a box of its own:
    // the grid holds the verses, each named by its own number.
    val gridEntries = sectionEntries.filter { it.subSection.isBlank() || it.heading != it.subSection }
    val verseLetter = PaneLabels.verseLetter(entries.map { it.heading }, sectionLetter, chapterLetter)
    val activeEntry = gridEntries.firstOrNull { it.id == activeEntryId } ?: sectionEntries.firstOrNull()
    val sectionName = sectionEntries.firstOrNull()?.subSection.orEmpty()

    // The section's adhikaraṇas, in the order they are read: a sūtra text is
    // read by them, and the grid cannot show them.
    val adhikaranas = entries
        .filter { it.subSection == navSubSection && it.adhikarana.isNotBlank() }
        .distinctBy { it.adhikarana }

    val gridState = rememberLazyGridState()
    // Only the page moves the grid: a section change must not slide the boxes
    // under the finger — the first tap after choosing a section landed on the
    // box the scroll had moved into place, which opened the section's first
    // verse instead of the one that was touched.
    LaunchedEffect(activeEntryId) {
        val at = gridEntries.indexOfFirst { it.id == activeEntryId }
        if (at >= 0) gridState.scrollToItem(at)
    }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .padding(horizontal = 10.dp, vertical = 12.dp)
    ) {
        Column(modifier = Modifier.weight(1f)) {
            Column(modifier = Modifier.weight(1f)) {
                Text(
                    t(lang, "विषयसूची", "Contents"),
                    style = MaterialTheme.typography.titleMedium,
                    fontWeight = FontWeight.Bold,
                    color = accentColor
                )
                Spacer(Modifier.height(6.dp))

                // The chapters: the unit's letter, one box per chapter.
                PaneNumberRow(letter = chapterLetter) {
                    items(book.chapters.size) { index ->
                        val ch = book.chapters[index]
                        PaneNumberBox(
                            label = localizedDigits(lang, ch.number),
                            selected = ch.number == navChapterNum
                        ) {
                            navChapterNum = ch.number
                            navSubSection = ch.entries
                                .firstOrNull { it.subSection.isNotBlank() }?.subSection.orEmpty()
                        }
                    }
                }

                // The sections of the chapter — a pāda, a brāhmaṇa, a khaṇḍa —
                // as the grantha names them.
                if (sectionLetter != null && subSections.size > 1) {
                    PaneNumberRow(letter = sectionLetter) {
                        items(subSections.size) { index ->
                            val sub = subSections[index]
                            PaneNumberBox(
                                label = PaneLabels.sectionNumber(sub) ?: "·",
                                selected = sub == navSubSection
                            ) { navSubSection = sub }
                        }
                    }
                }

                Spacer(Modifier.height(6.dp))
                HorizontalDivider(color = MaterialTheme.colorScheme.outlineVariant)
                Spacer(Modifier.height(4.dp))

                // The verses: their letter and the section's name as a sub-head,
                // and the numbers in a grid below — the numbers scroll, the
                // letter stays.
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    PaneLetter(verseLetter)
                    if (sectionName.isNotBlank()) {
                        Text(
                            text = sectionName,
                            fontFamily = LocalScriptureFamily.current,
                            fontSize = 13.5.sp,
                            color = MaterialTheme.colorScheme.onSurfaceVariant,
                            maxLines = 1,
                            overflow = TextOverflow.Ellipsis
                        )
                    }
                }
                Spacer(Modifier.height(4.dp))
                LazyVerticalGrid(
                    columns = GridCells.Fixed(6),
                    state = gridState,
                    modifier = Modifier
                        .fillMaxWidth()
                        .weight(1f)
                        .padding(start = 28.dp),
                    horizontalArrangement = Arrangement.spacedBy(6.dp),
                    verticalArrangement = Arrangement.spacedBy(6.dp)
                ) {
                    items(gridEntries.size, key = { gridEntries[it].id }) { index ->
                        val entry = gridEntries[index]
                        PaneNumberBox(
                            label = PaneLabels.verseNumber(entry.heading) ?: "·",
                            selected = entry.id == activeEntryId
                        ) { onSelectEntry(navChapterNum, entry.id) }
                    }
                }
            }

            if (adhikaranas.isNotEmpty()) {
                HorizontalDivider(color = MaterialTheme.colorScheme.outlineVariant)
                spacer(6.dp)
                Text(
                    t(lang, "अधिकरणानि", "Adhikaraṇas"),
                    style = MaterialTheme.typography.labelSmall.copy(fontSize = 12.sp),
                    fontWeight = FontWeight.SemiBold,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
                spacer(2.dp)
                LazyColumn(
                    modifier = Modifier
                        .fillMaxWidth()
                        .heightIn(max = 160.dp)
                ) {
                    items(adhikaranas, key = { it.id }) { entry ->
                        val selected = entry.id == activeEntry?.id
                        Text(
                            text = entry.adhikarana,
                            fontFamily = LocalScriptureFamily.current,
                            fontSize = 13.sp,
                            fontWeight = FontWeight.Bold,
                            color = if (selected) accentColor else MaterialTheme.colorScheme.onSurface,
                            maxLines = 2,
                            overflow = TextOverflow.Ellipsis,
                            modifier = Modifier
                                .fillMaxWidth()
                                .clip(RoundedCornerShape(6.dp))
                                .background(
                                    if (selected) accentColor.copy(alpha = 0.14f)
                                    else Color.Transparent
                                )
                                .clickable { onSelectEntry(navChapterNum, entry.id) }
                                .padding(horizontal = 7.dp, vertical = 4.dp)
                        )
                    }
                }
            }
        }

        if (activeEntry != null) {
            HorizontalDivider(color = MaterialTheme.colorScheme.outlineVariant)
            spacer(6.dp)
            PaneCaption(activeEntry, accentColor)
        }
    }
}

/** The room between two parts of the pane. */
@Composable
private fun spacer(height: Dp) {
    Spacer(Modifier.height(height))
}

/** One level of the pane: its letter pinned at the left, and its numbers in a
 *  scrolling row beside it — the letter never scrolls away. */
@Composable
private fun PaneNumberRow(
    letter: String,
    content: androidx.compose.foundation.lazy.LazyListScope.() -> Unit
) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .padding(vertical = 2.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        PaneLetter(letter)
        LazyRow(
            modifier = Modifier.weight(1f),
            horizontalArrangement = Arrangement.spacedBy(6.dp)
        ) {
            content()
        }
    }
}

/** The Devanagari letter a level is headed by. */
@Composable
private fun PaneLetter(letter: String) {
    Text(
        text = letter,
        fontFamily = LocalScriptureFamily.current,
        fontSize = 15.sp,
        fontWeight = FontWeight.Bold,
        color = MaterialTheme.colorScheme.primary,
        maxLines = 1,
        modifier = Modifier.width(28.dp)
    )
}

/** One number of the pane: a little box, filled when it is the one being read. */
@Composable
private fun PaneNumberBox(
    label: String,
    selected: Boolean,
    onClick: () -> Unit
) {
    val shape = RoundedCornerShape(8.dp)
    Box(
        modifier = Modifier
            .size(40.dp)
            .clip(shape)
            .background(
                if (selected) MaterialTheme.colorScheme.primary
                else Color.Transparent
            )
            .border(
                width = 1.dp,
                color = if (selected) MaterialTheme.colorScheme.primary
                else MaterialTheme.colorScheme.outlineVariant,
                shape = shape
            )
            .clickable(onClick = onClick),
        contentAlignment = Alignment.Center
    ) {
        Text(
            text = label,
            fontFamily = LocalScriptureFamily.current,
            fontSize = 14.sp,
            fontWeight = FontWeight.Bold,
            color = if (selected) MaterialTheme.colorScheme.onPrimary
            else MaterialTheme.colorScheme.onSurface,
            maxLines = 1
        )
    }
}

/** The verse being read, named under its grid — the one place the pane keeps
 *  words rather than numbers. */
@Composable
private fun PaneCaption(entry: VerseEntry, accentColor: Color) {
    Column(modifier = Modifier.fillMaxWidth()) {
        if (entry.adhikarana.isNotBlank()) {
            Text(
                text = entry.adhikarana,
                fontFamily = LocalScriptureFamily.current,
                fontSize = 11.sp,
                fontWeight = FontWeight.Bold,
                color = accentColor,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
        }
        Text(
            text = entry.heading,
            fontFamily = LocalScriptureFamily.current,
            fontSize = 15.sp,
            fontWeight = FontWeight.Bold,
            maxLines = 1,
            overflow = TextOverflow.Ellipsis
        )
        val snippet = entry.moola.ifBlank { entry.bhashya }
        if (snippet.isNotBlank()) {
            Text(
                text = snippet.replace('\n', ' '),
                fontFamily = LocalScriptureFamily.current,
                fontSize = 12.5.sp,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
        }
    }
}


@OptIn(ExperimentalMaterial3Api::class, ExperimentalLayoutApi::class)
@Composable
fun ReadingSettingsSheet(
    scriptureFamily: FontFamily = ScriptureFontFamily,
    granthaFont: Boolean = true,
    onGranthaFontChanged: (Boolean) -> Unit = {},
    lang: UiLanguage,
    uiLanguage: UiLanguage,
    onUiLanguageChanged: (UiLanguage) -> Unit,
    uiScale: Float = DEFAULT_UI_SCALE,
    onUiScaleChanged: (Float) -> Unit = {},
    readingTheme: ReadingTheme,
    onThemeChanged: (ReadingTheme) -> Unit,
    sepiaWarmth: Float,
    onSepiaWarmthChanged: (Float) -> Unit,
    fontSize: Float,
    onFontSizeChanged: (Float) -> Unit,
    lineSpacing: Float,
    onLineSpacingChanged: (Float) -> Unit,
    tapZonesEnabled: Boolean,
    onTapZonesEnabledChanged: (Boolean) -> Unit,
    hapticsEnabled: Boolean = true,
    onHapticsEnabledChanged: (Boolean) -> Unit = {},
    pageAnimationEnabled: Boolean = false,
    onPageAnimationEnabledChanged: (Boolean) -> Unit = {},
    volumeKeysEnabled: Boolean,
    onVolumeKeysEnabledChanged: (Boolean) -> Unit,
    keepScreenOn: Boolean,
    onKeepScreenOnChanged: (Boolean) -> Unit,
    hideTopBar: Boolean,
    onHideTopBarChanged: (Boolean) -> Unit,
    landscapeHideTopBar: Boolean = true,
    onLandscapeHideTopBarChanged: (Boolean) -> Unit = {},
    autoHideSeconds: Int,
    onAutoHideSecondsChanged: (Int) -> Unit,
    orientationLock: OrientationLock,
    onOrientationLockChanged: (OrientationLock) -> Unit,
    brightness: Float,
    onBrightnessChanged: (Float) -> Unit,
    onShowWelcome: (() -> Unit)? = null,
    onShowUpdates: (() -> Unit)? = null,
    onSaveCrashReport: (() -> Unit)? = null,
    onOpenWebsite: (() -> Unit)? = null,
    onOpenGitHub: (() -> Unit)? = null,
    onDismiss: () -> Unit,
) {
    ModalBottomSheet(
        onDismissRequest = onDismiss,
        sheetState = rememberModalBottomSheetState(skipPartiallyExpanded = true),
        // No scrim: it turned the sepia app bar behind the sheet grey.
        scrimColor = Color.Transparent
    ) {
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .padding(horizontal = 20.dp, vertical = 4.dp)
        ) {
            Text(
                t(lang, "पठन-विन्यासः", "Reading settings"),
                style = MaterialTheme.typography.titleMedium,
                fontWeight = FontWeight.Bold
            )
            Spacer(Modifier.height(10.dp))
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.spacedBy(16.dp)
            ) {
                Column(modifier = Modifier.weight(0.44f)) {
                    Text(
                        t(lang, "भाषा", "Language"),
                        style = MaterialTheme.typography.labelLarge,
                        modifier = Modifier.padding(top = 6.dp)
                    )
                    FlowRow(
                        horizontalArrangement = Arrangement.spacedBy(6.dp),
                        verticalArrangement = Arrangement.spacedBy(6.dp),
                        modifier = Modifier.padding(top = 8.dp)
                    ) {
                        UiLanguage.entries.forEach { choice ->
                            SettingsCompactChip(
                                label = choice.label,
                                selected = uiLanguage == choice
                            ) { onUiLanguageChanged(choice) }
                        }
                    }
                }
                Column(modifier = Modifier.weight(0.56f)) {
                    Text(
                        t(lang, "अक्षर-वंशः", "Typeface"),
                        style = MaterialTheme.typography.labelLarge,
                        modifier = Modifier.padding(top = 6.dp)
                    )
                    FlowRow(
                        horizontalArrangement = Arrangement.spacedBy(6.dp),
                        verticalArrangement = Arrangement.spacedBy(6.dp),
                        modifier = Modifier.padding(top = 8.dp)
                    ) {
                        SettingsCompactChip(
                            label = t(lang, "ग्रन्थाक्षरम्", "Grantha serif"),
                            selected = granthaFont
                        ) { onGranthaFontChanged(true) }
                        SettingsCompactChip(
                            label = t(lang, "यन्त्राक्षरम्", "Device face"),
                            selected = !granthaFont
                        ) { onGranthaFontChanged(false) }
                    }
                }
            }
            Spacer(Modifier.height(10.dp))
            Column(
                modifier = Modifier
                    .fillMaxWidth()
                    .weight(1f, fill = false)
                    .verticalScroll(rememberScrollState())
            ) {

            SettingsSectionTitle(t(lang, "पठनम्", "Reading"))
            SettingsSwitchRow(
                label = t(lang, "स्पर्श-क्षेत्राणि", "Tap zones"),
                checked = tapZonesEnabled,
                onCheckedChange = onTapZonesEnabledChanged
            )
            SettingsSwitchRow(
                label = t(lang, "स्पर्श-स्पन्दः", "Haptics"),
                checked = hapticsEnabled,
                onCheckedChange = onHapticsEnabledChanged
            )
            SettingsSwitchRow(
                label = t(lang, "पृष्ठ-परिवर्तन-चलनम्", "Animate page turns"),
                checked = pageAnimationEnabled,
                onCheckedChange = onPageAnimationEnabledChanged
            )
            Text(
                t(lang, "न = तत्क्षणम्", "Off = instant"),
                style = MaterialTheme.typography.bodySmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                modifier = Modifier.padding(bottom = 4.dp)
            )
            SettingsSwitchRow(
                label = t(lang, "शब्द-कुञ्जिकाः", "Volume keys"),
                checked = volumeKeysEnabled,
                onCheckedChange = onVolumeKeysEnabledChanged
            )
            SettingsSwitchRow(
                label = t(lang, "नेत्रं जागरयतु", "Keep screen on"),
                checked = keepScreenOn,
                onCheckedChange = onKeepScreenOnChanged
            )
            Text(
                t(lang, "स्वतः-लोपः", "Auto-hide bars"),
                style = MaterialTheme.typography.labelLarge
            )
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                listOf(0, 3, 5).forEach { seconds ->
                    AppFilterChip(
                        selected = autoHideSeconds == seconds,
                        onClick = { onAutoHideSecondsChanged(seconds) },
                        label = { Text(autoHideLabel(lang, seconds)) }
                    )
                }
            }
            Text(
                t(lang, "दिशा", "Orientation"),
                style = MaterialTheme.typography.labelLarge,
                modifier = Modifier.padding(top = 6.dp)
            )
            Row(
                modifier = Modifier.horizontalScroll(rememberScrollState()),
                horizontalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                OrientationLock.entries.forEach { mode ->
                    AppFilterChip(
                        selected = orientationLock == mode,
                        onClick = { onOrientationLockChanged(mode) },
                        label = { Text(orientationLabel(lang, mode)) }
                    )
                }
            }

            SettingsSectionTitle(t(lang, "निमज्जनम्", "Immersive"))
            SettingsSwitchRow(
                label = t(lang, "शीर्ष-पट्टिकां लोपय", "Hide top bar"),
                checked = hideTopBar,
                onCheckedChange = onHideTopBarChanged
            )
            SettingsSwitchRow(
                label = t(
                    lang,
                    "स्थलाकृतौ शीर्ष-पट्टिका अपि लोपय",
                    "In landscape hide the top bar too"
                ),
                checked = landscapeHideTopBar,
                onCheckedChange = onLandscapeHideTopBarChanged
            )
            Text(
                t(
                    lang,
                    "मध्ये स्पृश्य पट्टिकाः पुनः दर्शयतु।",
                    "Tap the centre of the page to show the bars again."
                ),
                style = MaterialTheme.typography.bodySmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant
            )

            SettingsSectionTitle(t(lang, "वर्ण-विन्यासः", "Display"))
            Text(t(lang, "वर्णः", "Theme"), style = MaterialTheme.typography.labelLarge)
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .horizontalScroll(rememberScrollState()),
                horizontalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                ReadingTheme.entries.forEach { theme ->
                    AppFilterChip(
                        selected = readingTheme == theme,
                        onClick = { onThemeChanged(theme) },
                        label = { Text(themeLabel(lang, theme)) }
                    )
                }
            }
            if (readingTheme == ReadingTheme.SEPIA) {
                SettingLabelWithReset(
                    label = t(
                        lang,
                        "पत्र-च्छाया : ${(sepiaWarmth * 100).toInt()}%",
                        "Sepia warmth: ${(sepiaWarmth * 100).toInt()}%"
                    ),
                    resetEnabled = abs(sepiaWarmth - DEFAULT_SEPIA_WARMTH) > 0.001f,
                    resetDescription = t(
                        lang,
                        "पत्र-च्छायां १५% इति पुनःस्थापय",
                        "Reset sepia warmth to 15%"
                    ),
                    onReset = { onSepiaWarmthChanged(DEFAULT_SEPIA_WARMTH) }
                )
                Slider(
                    value = sepiaWarmth,
                    onValueChange = onSepiaWarmthChanged,
                    valueRange = 0f..1f
                )
            }
            SettingLabelWithReset(
                label = t(
                    lang,
                    "अक्षर-परिमाणम् : ${fontSize.toInt()}",
                    "Text size: ${fontSize.toInt()}"
                ),
                resetEnabled = abs(fontSize - DEFAULT_FONT_SIZE) > 0.01f,
                resetDescription = t(
                    lang,
                    "अक्षर-परिमाणं १८ इति पुनःस्थापय",
                    "Reset text size to 18"
                ),
                onReset = { onFontSizeChanged(DEFAULT_FONT_SIZE) }
            )
            Slider(
                value = fontSize,
                onValueChange = onFontSizeChanged,
                valueRange = 14f..28f
            )
            SettingLabelWithReset(
                label = t(
                    lang,
                    "पङ्क्ति-अन्तरालः : ${"%.2f".format(lineSpacing)}",
                    "Line spacing: ${"%.2f".format(lineSpacing)}"
                ),
                resetEnabled = abs(lineSpacing - DEFAULT_LINE_SPACING) > 0.005f,
                resetDescription = t(
                    lang,
                    "पङ्क्ति-अन्तरालं १.५५ इति पुनःस्थापय",
                    "Reset line spacing to 1.55"
                ),
                onReset = { onLineSpacingChanged(DEFAULT_LINE_SPACING) }
            )
            Slider(
                value = lineSpacing,
                onValueChange = onLineSpacingChanged,
                valueRange = 1.3f..2.0f
            )
            SettingsSwitchRow(
                label = t(lang, "व्यवस्था-दीप्तिः", "System brightness"),
                checked = brightness < 0f,
                onCheckedChange = { useSystem ->
                    onBrightnessChanged(if (useSystem) -1f else 0.15f)
                }
            )
            if (brightness >= 0f) {
                Text(
                    t(
                        lang,
                        "दीप्तिः : ${(brightness * 100).toInt()}%",
                        "Brightness: ${(brightness * 100).toInt()}%"
                    ),
                    style = MaterialTheme.typography.labelLarge
                )
                Slider(
                    value = brightness.coerceIn(0.05f, 1f),
                    onValueChange = onBrightnessChanged,
                    valueRange = 0.05f..1f
                )
            }
            // The interface language and its text size stay here as well as in
            // the three dots, so someone who cannot read the Sanskrit labels can
            // still switch without finding the menu first.
            Spacer(Modifier.height(8.dp))
            Text(
                t(
                    lang,
                    "अक्षर-विन्यासः : ${(uiScale * 100).toInt()}%",
                    "Interface text: ${(uiScale * 100).toInt()}%"
                ),
                style = MaterialTheme.typography.labelLarge,
                modifier = Modifier.padding(top = 6.dp)
            )
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .horizontalScroll(rememberScrollState()),
                horizontalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                listOf(1f, 1.1f, 1.2f).forEach { step ->
                    AppFilterChip(
                        selected = kotlin.math.abs(uiScale - step) < 0.01f,
                        onClick = { onUiScaleChanged(step) },
                        label = { Text("${(step * 100).toInt()}%") }
                    )
                }
            }
            Spacer(Modifier.height(8.dp))
            if (onShowWelcome != null || onShowUpdates != null || onOpenWebsite != null || onOpenGitHub != null) {
                SettingsSectionTitle(t(lang, "अधिकम्", "More"))
                if (onSaveCrashReport != null) {
                    SettingsCrashRow(
                        label = t(lang, "दोषविवरणं रक्षतु", "Save crash report"),
                        icon = {
                            Icon(
                                Icons.Default.Save,
                                contentDescription = t(lang, "दोषविवरणं रक्षतु", "Save crash report"),
                                tint = MaterialTheme.colorScheme.primary
                            )
                        }
                    ) {
                        onDismiss()
                        onSaveCrashReport()
                    }
                    Spacer(Modifier.height(16.dp))
                }
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.SpaceBetween
                ) {
                    if (onShowWelcome != null) {
                        SettingsMoreIconButton(
                            icon = {
                                Icon(
                                    painterResource(R.drawable.ic_namaste),
                                    contentDescription = t(lang, "स्वागत-परिचयः", "Welcome"),
                                    modifier = Modifier.size(24.dp)
                                )
                            }
                        ) {
                            onDismiss()
                            onShowWelcome()
                        }
                    }
                    if (onShowUpdates != null) {
                        SettingsMoreIconButton(
                            icon = {
                                Icon(
                                    Icons.Default.Info,
                                    contentDescription = t(lang, "अद्यतनानि", "Updates")
                                )
                            }
                        ) {
                            onDismiss()
                            onShowUpdates()
                        }
                    }
                    if (onOpenWebsite != null) {
                        SettingsMoreIconButton(
                            icon = {
                                Icon(
                                    Icons.Default.Public,
                                    contentDescription = t(lang, "जालस्थानम्", "Website")
                                )
                            }
                        ) {
                            onDismiss()
                            onOpenWebsite()
                        }
                    }
                    if (onOpenGitHub != null) {
                        SettingsMoreIconButton(
                            icon = {
                                Icon(
                                    painterResource(R.drawable.ic_github),
                                    contentDescription = "GitHub",
                                    modifier = Modifier.size(24.dp)
                                )
                            }
                        ) {
                            onDismiss()
                            onOpenGitHub()
                        }
                    }
                }
            }
            Spacer(Modifier.height(20.dp))
            }
        }
    }
}

/**
 * A numeric setting's label with its value inline and a reset button right
 * beside it. The three numeric display settings share this, as beta does.
 */
@Composable
private fun SettingLabelWithReset(
    label: String,
    resetEnabled: Boolean,
    resetDescription: String,
    onReset: () -> Unit
) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .padding(top = 6.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Text(text = label, style = MaterialTheme.typography.labelLarge)
        IconButton(
            onClick = onReset,
            enabled = resetEnabled,
            modifier = Modifier.size(36.dp)
        ) {
            Icon(
                imageVector = Icons.Default.Refresh,
                contentDescription = resetDescription,
                modifier = Modifier.size(20.dp)
            )
        }
        Spacer(Modifier.weight(1f))
    }
}

/**
 * One verse in the search answer: where it is, then a line per place the query
 * occurs, each named for the layer it was found in.
 */
@Composable
private fun SearchVerseCard(
    verse: VerseSearchHit,
    bookTitleSa: String,
    query: String,
    cardColor: Color,
    accentColor: Color,
    textColor: Color,
    onClick: () -> Unit
) {
    ElevatedCard(
        colors = CardDefaults.elevatedCardColors(containerColor = cardColor),
        modifier = Modifier
            .fillMaxWidth()
            .clickable(onClick = onClick)
    ) {
        Column(modifier = Modifier.padding(12.dp)) {
            Text(
                text = buildString {
                    if (bookTitleSa.isNotBlank()) {
                        append(bookTitleSa)
                        append(" · ")
                    }
                    append("${verse.chapterNumber} (${verse.chapterTitleSa})")
                    if (verse.entry.heading.isNotBlank()) {
                        append(" • ")
                        append(verse.entry.heading)
                    }
                },
                style = MaterialTheme.typography.labelMedium,
                color = accentColor,
                fontWeight = FontWeight.Bold,
                maxLines = 2,
                overflow = TextOverflow.Ellipsis
            )
            for (match in verse.matches) {
                Row(
                    modifier = Modifier.padding(top = 6.dp),
                    verticalAlignment = Alignment.Top
                ) {
                    Text(
                        text = match.layerSa,
                        style = MaterialTheme.typography.labelSmall.copy(fontSize = 10.sp),
                        color = accentColor,
                        maxLines = 1,
                        modifier = Modifier
                            .background(accentColor.copy(alpha = 0.12f), RoundedCornerShape(6.dp))
                            .padding(horizontal = 5.dp, vertical = 1.dp)
                    )
                    Spacer(Modifier.width(8.dp))
                    Text(
                        text = highlightQueryText(match.snippet, query),
                        style = MaterialTheme.typography.bodySmall,
                        color = textColor
                    )
                }
            }
        }
    }
}

@Composable
private fun SettingsSectionTitle(text: String) {
    Text(
        text = text,
        style = MaterialTheme.typography.titleSmall,
        color = MaterialTheme.colorScheme.primary,
        fontWeight = FontWeight.Bold,
        modifier = Modifier.padding(top = 16.dp, bottom = 4.dp)
    )
}

@Composable
private fun SettingsCompactChip(label: String, selected: Boolean, onClick: () -> Unit) {
    Surface(
        modifier = Modifier.clickable(onClick = onClick),
        shape = RoundedCornerShape(50),
        color = if (selected) {
            MaterialTheme.colorScheme.primary
        } else {
            MaterialTheme.colorScheme.surfaceVariant
        }
    ) {
        Text(
            label,
            color = if (selected) {
                MaterialTheme.colorScheme.onPrimary
            } else {
                MaterialTheme.colorScheme.onSurfaceVariant
            },
            fontWeight = if (selected) FontWeight.Bold else FontWeight.Normal,
            fontSize = 13.sp,
            maxLines = 1,
            modifier = Modifier.padding(horizontal = 11.dp, vertical = 8.dp)
        )
    }
}

@Composable
private fun SettingsCrashRow(
    label: String,
    icon: @Composable () -> Unit,
    onClick: () -> Unit
) {
    Surface(
        modifier = Modifier.fillMaxWidth().clickable(onClick = onClick),
        shape = RoundedCornerShape(16.dp),
        color = MaterialTheme.colorScheme.surfaceVariant
    ) {
        Row(
            modifier = Modifier.padding(horizontal = 10.dp, vertical = 8.dp),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Surface(
                modifier = Modifier.size(38.dp),
                shape = CircleShape,
                color = MaterialTheme.colorScheme.secondaryContainer
            ) {
                Box(contentAlignment = Alignment.Center) {
                    icon()
                }
            }
            Spacer(Modifier.width(14.dp))
            Text(label)
            Spacer(Modifier.weight(1f))
            Text("›", color = MaterialTheme.colorScheme.onSurfaceVariant)
        }
    }
}

@Composable
private fun SettingsMoreIconButton(
    icon: @Composable () -> Unit,
    onClick: () -> Unit
) {
    Surface(
        modifier = Modifier.size(54.dp).clickable(onClick = onClick),
        shape = CircleShape,
        color = MaterialTheme.colorScheme.surfaceVariant,
        tonalElevation = 2.dp
    ) {
        Box(contentAlignment = Alignment.Center) {
            icon()
        }
    }
}

@Composable
private fun SettingsSwitchRow(
    label: String,
    checked: Boolean,
    onCheckedChange: (Boolean) -> Unit
) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .clickable { onCheckedChange(!checked) }
            .padding(vertical = 2.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Text(
            text = label,
            style = MaterialTheme.typography.bodyMedium,
            modifier = Modifier.weight(1f)
        )
        Switch(checked = checked, onCheckedChange = onCheckedChange)
    }
}

/** Chip with a solid filled selected state; no checkmark, no border, no inner band. */
@Composable
fun AppFilterChip(
    selected: Boolean,
    onClick: () -> Unit,
    label: @Composable () -> Unit,
    modifier: Modifier = Modifier
) {
    Surface(
        onClick = onClick,
        modifier = modifier,
        shape = RoundedCornerShape(50),
        color = if (selected) {
            MaterialTheme.colorScheme.primary
        } else {
            Color.Transparent
        },
        contentColor = if (selected) {
            MaterialTheme.colorScheme.onPrimary
        } else {
            MaterialTheme.colorScheme.onSurfaceVariant
        },
        border = if (selected) {
            null
        } else {
            BorderStroke(1.dp, MaterialTheme.colorScheme.outline)
        }
    ) {
        ProvideTextStyle(MaterialTheme.typography.labelLarge) {
            Box(
                modifier = Modifier.padding(horizontal = 14.dp, vertical = 6.dp),
                contentAlignment = Alignment.Center
            ) {
                label()
            }
        }
    }
}
