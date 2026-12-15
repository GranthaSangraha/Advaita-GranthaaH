package com.advaitagranthaah.reader.ui

import android.content.Intent
import android.net.Uri
import android.widget.Toast
import androidx.activity.compose.BackHandler
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.background
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.lazy.grid.GridCells
import androidx.compose.foundation.lazy.grid.GridItemSpan
import androidx.compose.foundation.lazy.grid.LazyVerticalGrid
import androidx.compose.foundation.lazy.grid.itemsIndexed
import androidx.compose.foundation.lazy.grid.items
import androidx.compose.foundation.clickable
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Bookmark
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Info
import androidx.compose.material.icons.filled.MenuBook
import androidx.compose.material.icons.filled.MoreVert
import androidx.compose.material.icons.filled.PlayArrow
import androidx.compose.material.icons.filled.Public
import androidx.compose.material.icons.filled.Search
import androidx.compose.material.icons.filled.Settings
import androidx.compose.material.icons.filled.Translate
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Rect
import androidx.compose.ui.layout.boundsInRoot
import androidx.compose.ui.layout.onGloballyPositioned
import androidx.compose.ui.focus.FocusRequester
import androidx.compose.ui.focus.focusRequester
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalConfiguration
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.unit.IntOffset
import androidx.compose.ui.window.Popup
import androidx.compose.ui.window.PopupProperties
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.advaitagranthaah.reader.R
import com.advaitagranthaah.reader.data.BookProgress
import com.advaitagranthaah.reader.data.CrashReport
import com.advaitagranthaah.reader.data.DEFAULT_UI_SCALE
import com.advaitagranthaah.reader.data.LastReadPosition
import com.advaitagranthaah.reader.data.OrientationLock
import com.advaitagranthaah.reader.model.BookmarkItem
import com.advaitagranthaah.reader.model.CatalogItem
import com.advaitagranthaah.reader.model.GlobalSearchHit
import com.advaitagranthaah.reader.model.ReadingTheme
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext

/** The four collection tabs, first tab is the whole library. */
private data class CollectionTab(val id: String, val titleSa: String, val titleEn: String)

private val collectionTabs = listOf(
    CollectionTab("all", "सर्वम्", "All"),
    CollectionTab("prasthana", "प्रस्थानत्रयी", "Prasthanatrayi"),
    CollectionTab("prakarana", "प्रकरणग्रन्थाः", "Prakarana Granthas"),
    CollectionTab("stotra", "स्तोत्राणि", "Stotras"),
    CollectionTab("shishya", "इतरे ग्रन्थाः", "Other Granthas")
)

private const val RELEASES_URL = "https://github.com/GranthaSangraha/Advaita-GranthaaH/releases"
private const val WEBSITE_URL = "https://advaita-granthaah.github.io/"
private const val GITHUB_URL = "https://github.com/GranthaSangraha/Advaita-GranthaaH"

/** Bottom-bar destinations. Display and overflow are menus, not tabs. */
enum class LibraryTab { LIBRARY, BOOKMARKS, SEARCH }

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun LibraryScreen(
    catalog: List<CatalogItem>,
    bookmarks: List<BookmarkItem>,
    lastRead: LastReadPosition?,
    readingTheme: ReadingTheme,
    sepiaWarmth: Float,
    fontSize: Float,
    lineSpacing: Float,
    uiLanguage: UiLanguage,
    onUiLanguageChanged: (UiLanguage) -> Unit,
    uiScale: Float = DEFAULT_UI_SCALE,
    onUiScaleChanged: (Float) -> Unit = {},
    granthaFont: Boolean = true,
    onGranthaFontChanged: (Boolean) -> Unit = {},
    /// The chapter and percentage each book was left at, for the bars.
    bookProgress: Map<String, BookProgress> = emptyMap(),
    initialShowOnboarding: Boolean = false,
    onOnboardingCompleted: () -> Unit = {},
    onThemeChanged: (ReadingTheme) -> Unit,
    onSepiaWarmthChanged: (Float) -> Unit,
    onRemoveBookmark: (BookmarkItem) -> Unit,
    onSearchAll: suspend (String) -> List<GlobalSearchHit>,
    onOpenBook: (CatalogItem, Int, String?, String?, String?) -> Unit,
    onFontSizeChanged: (Float) -> Unit = {},
    onLineSpacingChanged: (Float) -> Unit = {},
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
    hideTopBar: Boolean = false,
    onHideTopBarChanged: (Boolean) -> Unit = {},
    landscapeHideTopBar: Boolean = true,
    onLandscapeHideTopBarChanged: (Boolean) -> Unit = {},
    autoHideSeconds: Int = 0,
    onAutoHideSecondsChanged: (Int) -> Unit = {},
    orientationLock: OrientationLock = OrientationLock.AUTO,
    onOrientationLockChanged: (OrientationLock) -> Unit = {},
    brightness: Float = -1f,
    onBrightnessChanged: (Float) -> Unit = {},
    // The tab, the query and its answer live above this screen, so coming back
    // from a grantha lands on the same answer instead of an empty field.
    tab: LibraryTab = LibraryTab.LIBRARY,
    onTabChanged: (LibraryTab) -> Unit = {},
    query: String = "",
    onQueryChanged: (String) -> Unit = {},
    hits: List<GlobalSearchHit> = emptyList(),
    hitsQuery: String = "",
    onHitsLoaded: (String, List<GlobalSearchHit>) -> Unit = { _, _ -> }
) {
    val lang = uiLanguage
    val context = LocalContext.current
    val isTablet = LocalConfiguration.current.smallestScreenWidthDp >= 600
    val crashReportEnabled = CrashReport.isEnabled(context)
    val exportScope = rememberCoroutineScope()
    val exportCrashReport = rememberLauncherForActivityResult(
        ActivityResultContracts.CreateDocument("text/plain")
    ) { uri ->
        if (uri != null) exportScope.launch {
            val saved = withContext(Dispatchers.IO) {
                try {
                    val report = CrashReport.text(context)
                    context.contentResolver.openOutputStream(uri)?.use { out ->
                        out.write(report.toByteArray(Charsets.UTF_8))
                        true
                    } ?: false
                } catch (_: Exception) {
                    false
                }
            }
            val message = if (saved) t(lang, "दोषविवरणं रक्षितम्", "Crash report saved")
                else t(lang, "दोषविवरणं रक्षितुं न शक्तम्", "Could not save crash report")
            Toast.makeText(context, message, Toast.LENGTH_SHORT).show()
        }
    }

    var collection by rememberSaveable { mutableStateOf("all") }
    var categoryFilter by rememberSaveable { mutableStateOf("all") }
    var isSearching by remember { mutableStateOf(false) }
    var showOverflow by remember { mutableStateOf(false) }
    var showDisplay by remember { mutableStateOf(false) }
    var showAbout by remember { mutableStateOf(false) }
    var showOnboarding by rememberSaveable { mutableStateOf(initialShowOnboarding) }
    val searchFocus = remember { FocusRequester() }
    var searchFocusTick by remember { mutableIntStateOf(0) }
    val appVersion = remember {
        runCatching {
            context.packageManager.getPackageInfo(context.packageName, 0).versionName
        }.getOrNull().orEmpty()
    }

    // Tour anchors, measured in root coordinates like the overlay expects.
    val tourTargets = remember { mutableStateMapOf<TourTargetId, Rect>() }
    fun Modifier.tourTarget(id: TourTargetId): Modifier = this.onGloballyPositioned { coords ->
        val bounds = coords.boundsInRoot()
        if (!bounds.isEmpty) tourTargets[id] = bounds
    }

    LaunchedEffect(searchFocusTick) {
        if (searchFocusTick > 0) runCatching { searchFocus.requestFocus() }
    }
    BackHandler(enabled = showOnboarding) { showOnboarding = false }
    BackHandler(enabled = tab != LibraryTab.LIBRARY) { onTabChanged(LibraryTab.LIBRARY) }

    fun openUrl(url: String) {
        runCatching {
            context.startActivity(
                Intent(Intent.ACTION_VIEW, Uri.parse(url)).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
            )
        }
    }

    // Debounced whole-library search, shared by the search tab. An answer that
    // is already there for this query is kept, so a return from a grantha costs
    // nothing: the list is not searched again.
    LaunchedEffect(query, hitsQuery) {
        val q = query.trim()
        if (q.length < 2) {
            if (hits.isNotEmpty()) onHitsLoaded(q, emptyList())
            isSearching = false
            return@LaunchedEffect
        }
        // Already answered for this query — including "nothing found" — so a
        // return from a grantha never searches the forty texts again.
        if (hitsQuery.isNotBlank() && q == hitsQuery.trim()) {
            isSearching = false
            return@LaunchedEffect
        }
        isSearching = true
        delay(220)
        val found = onSearchAll(q)
        onHitsLoaded(q, found)
        isSearching = false
    }

    val lastReadItem = remember(catalog, lastRead) {
        lastRead?.let { position -> catalog.find { it.id == position.bookId } }
    }

    val visibleCatalog = remember(catalog, collection, categoryFilter) {
        catalog.filter { item ->
            (collection == "all" || item.collection == collection) &&
                (categoryFilter == "all" || item.category == categoryFilter)
        }
    }

    // Sticky group headers only when the view spans more than one category.
    val groups = remember(visibleCatalog) {
        visibleCatalog.groupBy { it.category }.toList()
    }

    val isBookmarksTab = tab == LibraryTab.BOOKMARKS
    val isSearchTab = tab == LibraryTab.SEARCH

    Scaffold(
        topBar = {
            // The bar sizes itself to its two lines: the bundled serif draws
            // taller than the device's face and a fixed 64 dp bar cut the
            // count's descenders (twoLineTopBarHeight).
            val barTitle = when {
                isBookmarksTab -> t(lang, "चिह्नितानि", "Bookmarks")
                isSearchTab -> t(lang, "अन्वेषणम्", "Search")
                else -> t(lang, "अद्वैतग्रन्थाः", "Advaita GranthaaH")
            }
            val barSubtitle = if (isBookmarksTab) {
                t(lang, "${bookmarks.size} चिह्नितानि", "${bookmarks.size} bookmarks")
            } else {
                t(lang, "${catalog.size} ग्रन्थाः", "${catalog.size} texts")
            }
            val barTitleStyle = MaterialTheme.typography.titleLarge.copy(
                fontWeight = FontWeight.Bold
            )
            val barSubtitleStyle = MaterialTheme.typography.bodySmall.copy(fontSize = 13.sp)
            TopAppBar(
                expandedHeight = twoLineTopBarHeight(
                    title = barTitle,
                    titleStyle = barTitleStyle,
                    subtitle = barSubtitle,
                    subtitleStyle = barSubtitleStyle
                ),
                navigationIcon = {
                    // Search is a page reached from the bar now that its tab is
                    // gone, so it needs the way back that system back also gives.
                    if (isSearchTab) {
                        IconButton(onClick = { onTabChanged(LibraryTab.LIBRARY) }) {
                            Icon(
                                Icons.Default.Close,
                                contentDescription = t(lang, "अन्वेषणं पिधेहि", "Close search")
                            )
                        }
                    }
                },
                title = {
                    Column {
                        Text(
                            text = barTitle,
                            style = barTitleStyle
                        )
                        Text(
                            text = barSubtitle,
                            style = barSubtitleStyle,
                            color = MaterialTheme.colorScheme.onSurfaceVariant
                        )
                    }
                },
                actions = {
                    // Search took the slot settings left, so a query is one tap
                    // from the collection; settings moved to the third tab.
                    IconButton(
                        onClick = {
                            onTabChanged(LibraryTab.SEARCH)
                            searchFocusTick++
                        },
                        modifier = Modifier.tourTarget(TourTargetId.SEARCH)
                    ) {
                        Icon(
                            Icons.Default.Search,
                            contentDescription = t(lang, "अन्वेषणम्", "Search")
                        )
                    }
                    Box {
                        IconButton(onClick = { showOverflow = true }) {
                            Icon(
                                Icons.Default.MoreVert,
                                contentDescription = t(lang, "अधिकम्", "More")
                            )
                        }
                                if (showOverflow) {
                                    // Quick appearance controls, judged on the library
                                    // itself: language, interface text size, theme.
                                    // Reader-only settings stay in the sheet.
                                    val otherLanguage = if (uiLanguage == UiLanguage.SA) {
                                        UiLanguage.EN
                                    } else {
                                        UiLanguage.SA
                                    }
                                    val density = LocalDensity.current
                                    Popup(
                                        alignment = Alignment.TopEnd,
                                        offset = with(density) {
                                            IntOffset((-8).dp.roundToPx(), 56.dp.roundToPx())
                                        },
                                        onDismissRequest = { showOverflow = false },
                                        properties = PopupProperties(focusable = true)
                                    ) {
                                        Surface(
                                            modifier = Modifier.width(316.dp),
                                            shape = RoundedCornerShape(16.dp),
                                            color = MaterialTheme.colorScheme.surfaceContainerHigh,
                                            tonalElevation = 8.dp,
                                            shadowElevation = 8.dp
                                        ) {
                                            Column(
                                                modifier = Modifier.padding(horizontal = 18.dp, vertical = 10.dp)
                                            ) {
                                                Row(
                                                    modifier = Modifier.fillMaxWidth()
                                                        .clickable {
                                                            showOverflow = false
                                                            onUiLanguageChanged(otherLanguage)
                                                        }
                                                        .padding(vertical = 12.dp),
                                                    verticalAlignment = Alignment.CenterVertically
                                                ) {
                                                    Icon(Icons.Default.Translate, contentDescription = null)
                                                    Spacer(Modifier.width(16.dp))
                                                    Text(
                                                        if (otherLanguage == UiLanguage.EN) {
                                                            t(lang, "आङ्ग्लम्", "English")
                                                        } else {
                                                            t(lang, "संस्कृतम्", "Sanskrit")
                                                        }
                                                    )
                                                }
                                                HorizontalDivider()
                                                Text(
                                                    t(
                                                        lang,
                                                        "अक्षर-विन्यासः : ${(uiScale * 100).toInt()}%",
                                                        "Interface text: ${(uiScale * 100).toInt()}%"
                                                    ),
                                                    style = MaterialTheme.typography.titleSmall,
                                                    color = MaterialTheme.colorScheme.primary,
                                                    fontWeight = FontWeight.Bold,
                                                    modifier = Modifier.padding(top = 16.dp, bottom = 8.dp)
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
                                                Text(
                                                    t(lang, "वर्णः", "Theme"),
                                                    style = MaterialTheme.typography.titleSmall,
                                                    color = MaterialTheme.colorScheme.primary,
                                                    fontWeight = FontWeight.Bold,
                                                    modifier = Modifier.padding(top = 16.dp, bottom = 8.dp)
                                                )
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
                                                Row(
                                                    modifier = Modifier.fillMaxWidth().padding(top = 10.dp),
                                                    horizontalArrangement = Arrangement.End
                                                ) {
                                                    TextButton(
                                                        onClick = {
                                                            showOverflow = false
                                                            showDisplay = true
                                                        }
                                                    ) {
                                                        Icon(
                                                            Icons.Default.Settings,
                                                            contentDescription = null,
                                                            modifier = Modifier.size(16.dp)
                                                        )
                                                        Spacer(Modifier.width(6.dp))
                                                        Text(t(lang, "विन्यासः", "All settings"))
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                    }
                }
            )
        },
        bottomBar = {
            NavigationBar {
                NavigationBarItem(
                    selected = tab == LibraryTab.LIBRARY,
                    onClick = { onTabChanged(LibraryTab.LIBRARY) },
                    icon = { Icon(Icons.Default.MenuBook, contentDescription = null) },
                    label = { NavLabel(t(lang, "ग्रन्थालयः", "Library")) }
                )
                NavigationBarItem(
                    selected = tab == LibraryTab.BOOKMARKS,
                    onClick = { onTabChanged(LibraryTab.BOOKMARKS) },
                    modifier = Modifier.tourTarget(TourTargetId.BOOKMARK),
                    icon = { Icon(Icons.Default.Bookmark, contentDescription = null) },
                    label = { NavLabel(t(lang, "चिह्नितानि", "Bookmarks")) }
                )
                NavigationBarItem(
                    // विन्यासः is a sheet, not a place of its own, so nothing
                    // is marked while it is open.
                    selected = false,
                    modifier = Modifier.tourTarget(TourTargetId.THEME),
                    onClick = { showDisplay = true },
                    icon = { Icon(Icons.Default.Settings, contentDescription = null) },
                    label = { NavLabel(t(lang, "विन्यासः", "Settings")) }
                )
            }
        }
    ) { padding ->
        Column(modifier = Modifier.fillMaxSize().padding(padding)) {
            when (tab) {
                LibraryTab.LIBRARY -> {
                    CollectionTabRow(
                        lang = lang,
                        modifier = Modifier.tourTarget(TourTargetId.FILTERS),
                        selected = collection,
                        onSelect = {
                            collection = it
                            categoryFilter = "all"
                        }
                    )
                    CategoryChips(
                        lang = lang,
                        collection = collection,
                        selected = categoryFilter,
                        onSelect = { categoryFilter = it }
                    )
                    LibraryList(
                        lang = lang,
                        isTablet = isTablet,
                        groups = groups,
                        continueItem = lastReadItem,
                        continueTarget = lastRead,
                        progress = bookProgress,
                        onContinue = { item, chapter, entryId ->
                            onOpenBook(item, chapter, entryId, null, null)
                        },
                        onOpen = { item -> onOpenBook(item, 1, null, null, null) },
                        firstRowTarget = Modifier.tourTarget(TourTargetId.FIRST_BOOK)
                    )
                }

                LibraryTab.BOOKMARKS -> BookmarksList(
                    lang = lang,
                    bookmarks = bookmarks,
                    isTablet = isTablet,
                    onOpen = { bm ->
                        catalog.find { it.id == bm.bookId }?.let { book ->
                            onOpenBook(book, bm.chapterNumber, bm.entryId, null, null)
                        }
                    },
                    onRemove = onRemoveBookmark
                )

                LibraryTab.SEARCH -> SearchPane(
                    lang = lang,
                    query = query,
                    onQueryChange = onQueryChanged,
                    focusRequester = searchFocus,
                    isSearching = isSearching,
                    hits = hits,
                    catalogSize = catalog.size,
                    isTablet = isTablet,
                    onOpenHit = { hit ->
                        // The tika the words were found in travels with the
                        // row, so the page shows that tika and not only the
                        // one the grantha usually opens with.
                        onOpenBook(
                            hit.catalogItem,
                            hit.chapterNumber,
                            hit.entry.id,
                            query.trim(),
                            hit.layerId.ifBlank { null }
                        )
                    }
                )
            }
        }
    }

    if (showDisplay) {
        ReadingSettingsSheet(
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
            onShowWelcome = { showOnboarding = true },
            onShowUpdates = { showAbout = true },
            onSaveCrashReport = if (crashReportEnabled) {
                { exportCrashReport.launch("AdvaitaGranthaaH-crash.txt") }
            } else {
                null
            },
            onOpenWebsite = { openUrl(WEBSITE_URL) },
            onOpenGitHub = { openUrl(GITHUB_URL) },
            onDismiss = { showDisplay = false }
        )
    }

    if (showAbout) {
        AlertDialog(
            onDismissRequest = { showAbout = false },
            title = { Text("अद्वैतग्रन्थाः", fontWeight = FontWeight.Bold) },
            text = {
                Column {
                    if (appVersion.isNotBlank()) {
                        Text(
                            t(lang, "संस्करणम् : $appVersion", "Version: $appVersion"),
                            style = MaterialTheme.typography.labelMedium,
                            color = MaterialTheme.colorScheme.primary,
                            fontWeight = FontWeight.Bold
                        )
                        Spacer(Modifier.height(8.dp))
                    }
                    Text(
                        t(
                            lang,
                            "अद्यतनानि जालचालकेन उद्घाट्यन्ते। स्थापनाय अनुमतयः न आवश्यक्यः।",
                            "Updates open in your browser. This app requests no network permission."
                        ),
                        style = MaterialTheme.typography.bodySmall
                    )
                }
            },
            confirmButton = {
                TextButton(onClick = { showAbout = false }) {
                    Text(t(lang, "पिधानम्", "Close"))
                }
            },
            dismissButton = {
                TextButton(onClick = { openUrl(RELEASES_URL) }) {
                    Text(t(lang, "अद्यतनं पश्य", "Releases"))
                }
            }
        )
    }

    if (showOnboarding && tab == LibraryTab.LIBRARY) {
        OnboardingTourOverlay(
            targets = tourTargets,
            onFinish = {
                showOnboarding = false
                onOnboardingCompleted()
            }
        )
    }
}

@Composable
private fun NavLabel(text: String) {
    Text(
        text = text,
        maxLines = 2,
        softWrap = false,
        overflow = TextOverflow.Ellipsis,
        textAlign = TextAlign.Center,
        style = MaterialTheme.typography.labelSmall
    )
}

@Composable
private fun CollectionTabRow(
    lang: UiLanguage,
    selected: String,
    onSelect: (String) -> Unit,
    modifier: Modifier = Modifier
) {
    val index = collectionTabs.indexOfFirst { it.id == selected }.coerceAtLeast(0)
    ScrollableTabRow(
        selectedTabIndex = index,
        modifier = modifier,
        edgePadding = 12.dp,
        containerColor = MaterialTheme.colorScheme.surface
    ) {
        collectionTabs.forEachIndexed { i, tab ->
            Tab(
                selected = i == index,
                onClick = { onSelect(tab.id) },
                text = {
                    Text(
                        t(lang, tab.titleSa, tab.titleEn),
                        fontWeight = if (i == index) FontWeight.Bold else FontWeight.Normal,
                        maxLines = 2,
                        overflow = TextOverflow.Ellipsis
                    )
                }
            )
        }
    }
}

/** Category filter as a compact row beneath the tabs; "all" shows every group. */
@Composable
private fun CategoryChips(
    lang: UiLanguage,
    collection: String,
    selected: String,
    onSelect: (String) -> Unit
) {
    val categories = remember(collection) {
        when (collection) {
            "prasthana" -> listOf("upanishad", "brahmasutra", "gita")
            "prakarana" -> listOf("shankara", "post")
            else -> emptyList()
        }
    }
    if (categories.isEmpty()) return
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .horizontalScroll(rememberScrollState())
            .padding(horizontal = 12.dp, vertical = 8.dp),
        horizontalArrangement = Arrangement.spacedBy(8.dp)
    ) {
        // The same chip the reader uses, so a selected filter is primary-on-page
        // in both screens instead of Material's low-contrast default fill.
        (listOf("all") + categories).forEach { cat ->
            AppFilterChip(
                selected = selected == cat,
                onClick = { onSelect(cat) },
                label = {
                    Text(
                        if (cat == "all") t(lang, "सर्वम्", "All")
                        else t(lang, categoryLabelSa(cat), categoryLabelEn(cat)),
                        maxLines = 2
                    )
                }
            )
        }
    }
}

@Composable
private fun LibraryList(
    lang: UiLanguage,
    isTablet: Boolean,
    groups: List<Pair<String, List<CatalogItem>>>,
    continueItem: CatalogItem?,
    continueTarget: LastReadPosition?,
    progress: Map<String, BookProgress> = emptyMap(),
    onContinue: (CatalogItem, Int, String?) -> Unit,
    onOpen: (CatalogItem) -> Unit,
    firstRowTarget: Modifier
) {
    val columns = if (isTablet) GridCells.Adaptive(minSize = 320.dp) else GridCells.Fixed(1)
    LazyVerticalGrid(
        columns = columns,
        contentPadding = PaddingValues(12.dp),
        horizontalArrangement = Arrangement.spacedBy(10.dp),
        verticalArrangement = Arrangement.spacedBy(8.dp),
        modifier = Modifier.fillMaxSize()
    ) {
        if (continueItem != null && continueTarget != null) {
            item(span = { GridItemSpan(maxLineSpan) }) {
                ContinueCard(
                    lang = lang,
                    item = continueItem,
                    chapter = continueTarget.chapterNumber,
                    percent = progress[continueItem.id]?.percent,
                    heading = progress[continueItem.id]?.heading,
                    onClick = {
                        val at = progress[continueItem.id]
                        onContinue(
                            continueItem,
                            continueTarget.chapterNumber,
                            at?.entryId?.takeIf { it.isNotBlank() } ?: continueTarget.entryId
                        )
                    }
                )
            }
        }
        groups.forEachIndexed { groupIndex, (category, rows) ->
            item(span = { GridItemSpan(maxLineSpan) }) {
                Text(
                    text = t(lang, categoryLabelSa(category), categoryLabelEn(category)),
                    style = MaterialTheme.typography.labelLarge,
                    color = readableAccent(
                        identityFor(rows.first().collection).accent,
                        MaterialTheme.colorScheme
                    ),
                    fontWeight = FontWeight.Bold,
                    modifier = Modifier
                        .fillMaxWidth()
                        .background(MaterialTheme.colorScheme.background)
                        .padding(top = 10.dp, bottom = 4.dp, start = 4.dp)
                )
            }
            itemsIndexed(rows, key = { _, row -> "book_${row.id}" }) { index, row ->
                GranthaRow(
                    lang = lang,
                    item = row,
                    percent = progress[row.id]?.percent,
                    heading = progress[row.id]?.heading,
                    // A grantha with a place recorded opens there, not at its
                    // first verse.
                    onClick = {
                        // A grantha with a place recorded opens there — at its
                        // verse when the verse is known, at its chapter when
                        // the record predates it.
                        val at = progress[row.id]
                        if (at != null) {
                            onContinue(row, at.chapter, at.entryId.takeIf { it.isNotBlank() })
                        } else {
                            onOpen(row)
                        }
                    },
                    modifier = if (groupIndex == 0 && index == 0) firstRowTarget else Modifier
                )
            }
        }
    }
}

/**
 * How far a grantha has been read: a thin bar and its percentage, under the
 * book's own line. A book never opened shows what it holds instead, so a
 * "0%" bar never has to stand for "not started".
 */
@Composable
private fun ProgressLine(lang: UiLanguage, percent: Int, modifier: Modifier = Modifier) {
    Row(
        modifier = modifier.fillMaxWidth(),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Box(
            modifier = Modifier
                .weight(1f)
                .height(3.dp)
                .clip(RoundedCornerShape(2.dp))
                .background(MaterialTheme.colorScheme.primary.copy(alpha = 0.18f))
        ) {
            Box(
                modifier = Modifier
                    .fillMaxHeight()
                    .fillMaxWidth(percent.coerceIn(0, 100) / 100f)
                    .clip(RoundedCornerShape(2.dp))
                    .background(MaterialTheme.colorScheme.primary)
            )
        }
        Spacer(Modifier.width(10.dp))
        Text(
            text = t(lang, "${localizedDigits(lang, percent)}%", "$percent%"),
            style = MaterialTheme.typography.labelMedium.copy(fontSize = 12.5.sp),
            color = MaterialTheme.colorScheme.primary,
            fontWeight = FontWeight.Bold
        )
    }
}

@Composable
private fun ContinueCard(
    lang: UiLanguage,
    item: CatalogItem,
    chapter: Int,
    percent: Int? = null,
    heading: String? = null,
    onClick: () -> Unit
) {
    val accent = readableAccent(identityFor(item.collection).accent, MaterialTheme.colorScheme)
    ElevatedCard(
        onClick = onClick,
        modifier = Modifier.fillMaxWidth(),
        colors = CardDefaults.elevatedCardColors(containerColor = MaterialTheme.colorScheme.surface)
    ) {
        Row(
            modifier = Modifier.padding(16.dp),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Column(modifier = Modifier.weight(1f)) {
                Text(
                    text = t(lang, "अनुवर्त्यताम्", "Continue reading"),
                    style = MaterialTheme.typography.labelMedium,
                    color = MaterialTheme.colorScheme.primary,
                    fontWeight = FontWeight.Bold,
                    maxLines = 2,
                    overflow = TextOverflow.Ellipsis
                )
                Spacer(Modifier.height(2.dp))
                Text(
                    text = item.titleSa,
                    style = MaterialTheme.typography.titleMedium,
                    fontWeight = FontWeight.Bold,
                    maxLines = 2,
                    overflow = TextOverflow.Ellipsis
                )
                Spacer(Modifier.height(4.dp))
                Text(
                    text = "$chapter ${item.divisionForCount(chapter)}",
                    style = MaterialTheme.typography.bodySmall.copy(fontSize = 13.5.sp, lineHeight = 20.sp),
                    color = MaterialTheme.colorScheme.primary
                )
                if (!heading.isNullOrBlank()) {
                    // Where reading stopped, in the text's own words, as the
                    // rows of the library say it.
                    Spacer(Modifier.height(2.dp))
                    Text(
                        text = heading,
                        style = MaterialTheme.typography.bodySmall.copy(fontSize = 12.5.sp),
                        color = MaterialTheme.colorScheme.primary,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                }
                if (percent != null) {
                    Spacer(Modifier.height(8.dp))
                    ProgressLine(lang = lang, percent = percent)
                }
            }
            Spacer(Modifier.width(12.dp))
            Box(
                modifier = Modifier
                    .size(40.dp)
                    .clip(CircleShape)
                    .background(accent),
                contentAlignment = Alignment.Center
            ) {
                Icon(
                    Icons.Default.PlayArrow,
                    contentDescription = t(lang, "अनुवर्त्यताम्", "Continue"),
                    tint = Color.White
                )
            }
        }
    }
}

/** A grantha in the list, carrying what main's card carried: title, how many
 *  commentaries it has, its author, and its division count. */
@Composable
private fun GranthaRow(
    lang: UiLanguage,
    item: CatalogItem,
    percent: Int? = null,
    heading: String? = null,
    onClick: () -> Unit,
    modifier: Modifier = Modifier
) {
    ElevatedCard(
        onClick = onClick,
        modifier = modifier.fillMaxWidth(),
        colors = CardDefaults.elevatedCardColors(containerColor = MaterialTheme.colorScheme.surface)
    ) {
        Column(modifier = Modifier.padding(16.dp)) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.SpaceBetween,
                verticalAlignment = Alignment.Top
            ) {
                Text(
                    text = item.titleSa,
                    style = MaterialTheme.typography.titleMedium,
                    fontWeight = FontWeight.Bold,
                    maxLines = 2,
                    overflow = TextOverflow.Ellipsis,
                    modifier = Modifier.weight(1f)
                )
                if (item.teekaNames.isNotEmpty()) {
                    Spacer(Modifier.width(8.dp))
                    Surface(
                        color = MaterialTheme.colorScheme.primary.copy(alpha = 0.16f),
                        shape = MaterialTheme.shapes.small
                    ) {
                        Text(
                            text = t(
                                lang,
                                "+${item.teekaNames.size} व्याख्या",
                                "+${item.teekaNames.size} commentaries"
                            ),
                            style = MaterialTheme.typography.labelMedium.copy(fontSize = 13.sp),
                            color = MaterialTheme.colorScheme.primary,
                            fontWeight = FontWeight.Bold,
                            modifier = Modifier.padding(horizontal = 8.dp, vertical = 2.dp)
                        )
                    }
                }
            }
            if (lang == UiLanguage.EN) {
                Spacer(Modifier.height(2.dp))
                Text(
                    text = item.titleEn,
                    style = MaterialTheme.typography.bodySmall.copy(fontSize = 13.sp),
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis
                )
            }
            if (item.authorSa.isNotBlank()) {
                Spacer(Modifier.height(4.dp))
                Text(
                    text = item.authorSa,
                    style = MaterialTheme.typography.bodySmall.copy(fontSize = 13.5.sp, lineHeight = 20.sp),
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
            }
            Spacer(Modifier.height(6.dp))
            val meta = buildString {
                if (item.teekaNameSa.isNotBlank()) {
                    append(item.teekaNameSa)
                    append(" • ")
                }
                if (lang == UiLanguage.EN) {
                    append("${item.chapterCount} ${item.divisionForCountEn()}")
                } else {
                    append("${item.chapterCount} ${item.divisionForCount()}")
                }
            }
            Text(
                text = meta,
                style = MaterialTheme.typography.bodySmall.copy(fontSize = 13.5.sp, lineHeight = 20.sp),
                color = MaterialTheme.colorScheme.primary
            )
            Spacer(Modifier.height(8.dp))
            if (!heading.isNullOrBlank()) {
                // Where reading stopped, in the text's own words.
                Text(
                    text = heading,
                    style = MaterialTheme.typography.bodySmall.copy(fontSize = 12.5.sp),
                    // In the accent, as the bar is: it is where you stopped,
                    // not another piece of the grantha's description.
                    color = MaterialTheme.colorScheme.primary,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis
                )
                Spacer(Modifier.height(6.dp))
            }
            if (percent != null) {
                ProgressLine(lang = lang, percent = percent)
            }
        }
    }
}

@Composable
private fun BookmarksList(
    lang: UiLanguage,
    bookmarks: List<BookmarkItem>,
    isTablet: Boolean,
    onOpen: (BookmarkItem) -> Unit,
    onRemove: (BookmarkItem) -> Unit
) {
    if (bookmarks.isEmpty()) {
        EmptyState(
            text = t(
                lang,
                "अद्यापि किमपि न चिह्नितम्। पठनसमये दीर्घं स्पृशतु।",
                "No bookmarks yet. Tap the bookmark icon on a verse while reading."
            )
        )
        return
    }
    // Grouped by grantha, so a long list of bookmarks is navigable the way the
    // library is: one heading per grantha, then its verses.
    val groups = remember(bookmarks) { bookmarks.groupBy { it.bookTitleSa }.toList() }
    val columns = if (isTablet) GridCells.Adaptive(minSize = 300.dp) else GridCells.Fixed(1)
    LazyVerticalGrid(
        columns = columns,
        contentPadding = PaddingValues(12.dp),
        horizontalArrangement = Arrangement.spacedBy(10.dp),
        verticalArrangement = Arrangement.spacedBy(8.dp),
        modifier = Modifier.fillMaxSize()
    ) {
        groups.forEach { (bookTitle, rows) ->
            item(span = { GridItemSpan(maxLineSpan) }) {
                Text(
                    text = "$bookTitle · ${rows.size}",
                    style = MaterialTheme.typography.labelLarge,
                    color = MaterialTheme.colorScheme.primary,
                    fontWeight = FontWeight.Bold,
                    modifier = Modifier
                        .fillMaxWidth()
                        .background(MaterialTheme.colorScheme.background)
                        .padding(top = 10.dp, bottom = 4.dp, start = 4.dp)
                )
            }
            items(rows, key = { "bm_${it.bookId}_${it.chapterNumber}_${it.entryId}" }) { bm ->
                ElevatedCard(
                    onClick = { onOpen(bm) },
                    modifier = Modifier.fillMaxWidth(),
                    colors = CardDefaults.elevatedCardColors(
                        containerColor = MaterialTheme.colorScheme.surface
                    )
                ) {
                    Row(
                        modifier = Modifier.padding(start = 12.dp, top = 12.dp, bottom = 12.dp),
                        verticalAlignment = Alignment.Top
                    ) {
                        Column(modifier = Modifier.weight(1f)) {
                            Text(
                                text = bm.heading,
                                style = MaterialTheme.typography.labelLarge,
                                color = MaterialTheme.colorScheme.primary,
                                fontWeight = FontWeight.Bold,
                                maxLines = 2,
                                overflow = TextOverflow.Ellipsis
                            )
                            if (bm.preview.isNotBlank()) {
                                Spacer(Modifier.height(4.dp))
                                Text(
                                    text = bm.preview,
                                    style = MaterialTheme.typography.bodySmall,
                                    maxLines = 2,
                                    overflow = TextOverflow.Ellipsis
                                )
                            }
                            Spacer(Modifier.height(4.dp))
                            Text(
                                text = "${bm.chapterNumber}",
                                style = MaterialTheme.typography.labelSmall,
                                color = MaterialTheme.colorScheme.onSurfaceVariant
                            )
                        }
                        IconButton(onClick = { onRemove(bm) }) {
                            Icon(
                                Icons.Default.Bookmark,
                                contentDescription = t(lang, "चिह्नं निष्कासयतु", "Remove bookmark"),
                                tint = MaterialTheme.colorScheme.onSurfaceVariant
                            )
                        }
                    }
                }
            }
        }
    }
}

@Composable
private fun SearchPane(
    lang: UiLanguage,
    query: String,
    onQueryChange: (String) -> Unit,
    focusRequester: FocusRequester,
    isSearching: Boolean,
    hits: List<GlobalSearchHit>,
    catalogSize: Int,
    isTablet: Boolean,
    onOpenHit: (GlobalSearchHit) -> Unit
) {
    Column(modifier = Modifier.fillMaxSize()) {
        OutlinedTextField(
            value = query,
            onValueChange = onQueryChange,
            modifier = Modifier
                .fillMaxWidth()
                .padding(horizontal = 12.dp, vertical = 8.dp)
                .focusRequester(focusRequester),
            placeholder = { Text(t(lang, "ग्रन्थान्वेषणम्", "Search all texts")) },
            leadingIcon = { Icon(Icons.Default.Search, contentDescription = null) },
            trailingIcon = {
                if (query.isNotEmpty()) {
                    IconButton(onClick = { onQueryChange("") }) {
                        Icon(
                            Icons.Default.Close,
                            contentDescription = t(lang, "अन्वेषणं मार्जयतु", "Clear search")
                        )
                    }
                }
            },
            singleLine = true
        )
        when {
            query.trim().length < 2 -> EmptyState(
                text = t(
                    lang,
                    "$catalogSize ग्रन्थेषु अन्वेषणाय कमपि द्वे अक्षरे लिखतु।",
                    "Type at least two characters to search $catalogSize texts."
                )
            )
            isSearching -> Box(Modifier.fillMaxSize(), contentAlignment = Alignment.Center) {
                CircularProgressIndicator()
            }
            hits.isEmpty() -> EmptyState(
                text = t(lang, "कोऽपि फलं न प्राप्तम्।", "No verses or commentary match \"${query.trim()}\".")
            )
            else -> {
                val columns = if (isTablet) GridCells.Adaptive(minSize = 320.dp) else GridCells.Fixed(1)
                LazyVerticalGrid(
                    columns = columns,
                    contentPadding = PaddingValues(12.dp),
                    horizontalArrangement = Arrangement.spacedBy(10.dp),
                    verticalArrangement = Arrangement.spacedBy(8.dp),
                    modifier = Modifier.fillMaxSize()
                ) {
                    item(span = { GridItemSpan(maxLineSpan) }) {
                        // Words first, then the verses they sit in: the count
                        // is of places, as the reader counts them and macOS
                        // shows them, not of rows.
                        val verses = hits.map { "${it.catalogItem.id}-${it.chapterNumber}-${it.entry.id}" }
                            .toSet().size
                        Column {
                            Text(
                                text = t(
                                    lang,
                                    "${localizedDigits(lang, hits.size)} उद्धरणानि प्रदर्शितानि · ${localizedDigits(lang, verses)} मन्त्रेषु",
                                    "${hits.size} matches shown · $verses verses"
                                ),
                                style = MaterialTheme.typography.labelMedium,
                                color = MaterialTheme.colorScheme.primary,
                                fontWeight = FontWeight.Bold
                            )
                            Text(
                                text = t(
                                    lang,
                                    "प्रत्येकग्रन्थस्य फलानि सीमितानि सन्ति। सर्वफलानि द्रष्टुं तस्मिन् ग्रन्थे अन्वेषणं करोतु।",
                                    "Results are limited for each text. Search within a text to see all its matches."
                                ),
                                style = MaterialTheme.typography.bodySmall,
                                color = MaterialTheme.colorScheme.onSurfaceVariant
                            )
                        }
                    }
                    items(
                        hits,
                        key = {
                            "hit_${it.catalogItem.id}_${it.chapterNumber}_${it.entry.id}_${it.layerId}_${it.matchIndex}"
                        }
                    ) { hit ->
                        ElevatedCard(
                            onClick = { onOpenHit(hit) },
                            modifier = Modifier.fillMaxWidth(),
                            colors = CardDefaults.elevatedCardColors(
                                containerColor = MaterialTheme.colorScheme.surface
                            )
                        ) {
                            Column(modifier = Modifier.padding(12.dp)) {
                                Text(
                                    text = "${hit.catalogItem.titleSa} · ${hit.entry.heading}",
                                    style = MaterialTheme.typography.labelLarge,
                                    color = MaterialTheme.colorScheme.primary,
                                    fontWeight = FontWeight.Bold,
                                    maxLines = 1,
                                    overflow = TextOverflow.Ellipsis
                                )
                                if (hit.layerSa.isNotBlank()) {
                                    Spacer(Modifier.height(4.dp))
                                    // The layer the words were found in names
                                    // itself, so a grantha with four tikas
                                    // says which one holds them.
                                    Text(
                                        text = t(lang, hit.layerSa, hit.layerEn),
                                        style = MaterialTheme.typography.labelSmall,
                                        color = MaterialTheme.colorScheme.primary,
                                        fontWeight = FontWeight.Bold
                                    )
                                }
                                Spacer(Modifier.height(4.dp))
                                Text(
                                    text = highlightQueryText(hit.snippet, query),
                                    style = MaterialTheme.typography.bodySmall,
                                    maxLines = 3,
                                    overflow = TextOverflow.Ellipsis
                                )
                            }
                        }
                    }
                }
            }
        }
    }
}

@Composable
private fun EmptyState(text: String) {
    Box(
        modifier = Modifier
            .fillMaxSize()
            .padding(24.dp),
        contentAlignment = Alignment.Center
    ) {
        Text(
            text = text,
            style = MaterialTheme.typography.bodyMedium,
            color = MaterialTheme.colorScheme.onSurfaceVariant,
            textAlign = TextAlign.Center
        )
    }
}
