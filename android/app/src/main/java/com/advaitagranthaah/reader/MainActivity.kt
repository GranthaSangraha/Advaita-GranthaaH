package com.advaitagranthaah.reader

import android.app.Activity
import android.content.Context
import android.content.ContextWrapper
import android.content.pm.ActivityInfo
import android.content.res.Configuration
import android.graphics.drawable.ColorDrawable
import android.os.Bundle
import android.view.KeyEvent
import android.view.WindowManager
import androidx.activity.ComponentActivity
import androidx.activity.compose.BackHandler
import androidx.activity.compose.setContent
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.*
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.toArgb
import androidx.compose.ui.platform.LocalView
import androidx.core.view.WindowCompat
import androidx.core.view.WindowInsetsCompat
import androidx.core.view.WindowInsetsControllerCompat
import com.advaitagranthaah.reader.data.BookProgress
import com.advaitagranthaah.reader.data.CrashReport
import com.advaitagranthaah.reader.data.LastReadPosition
import com.advaitagranthaah.reader.data.OfflineRepository
import com.advaitagranthaah.reader.data.OrientationLock
import com.advaitagranthaah.reader.model.CatalogItem
import com.advaitagranthaah.reader.model.GlobalSearchHit
import com.advaitagranthaah.reader.model.ReadingTheme
import com.advaitagranthaah.reader.model.ScriptureBook
import com.advaitagranthaah.reader.ui.granthaTypography
import com.advaitagranthaah.reader.ui.LibraryScreen
import com.advaitagranthaah.reader.ui.LibraryTab
import com.advaitagranthaah.reader.ui.LocalScriptureFamily
import com.advaitagranthaah.reader.ui.LocalUiLanguage
import com.advaitagranthaah.reader.ui.ReaderScreen
import com.advaitagranthaah.reader.ui.UiLanguage
import com.advaitagranthaah.reader.ui.granthaColorScheme
import com.advaitagranthaah.reader.ui.resolveReadingTheme
import com.advaitagranthaah.reader.ui.scriptureFamily
import android.hardware.Sensor
import android.hardware.SensorEvent
import android.hardware.SensorEventListener
import android.hardware.SensorManager
import kotlinx.coroutines.delay
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext

class MainActivity : ComponentActivity() {

    // Volume-key paging bridge. Updated from Compose; read from onKeyDown.
    private var readerPageTurn: ((Boolean) -> Unit)? = null
    private var readerPageTurnEnabled = false
    private var isReading = false

    override fun onKeyDown(keyCode: Int, event: KeyEvent): Boolean {
        if (readerPageTurnEnabled && isReading) {
            when (keyCode) {
                KeyEvent.KEYCODE_VOLUME_DOWN -> {
                    if (event.repeatCount == 0) readerPageTurn?.invoke(true)
                    return true
                }
                KeyEvent.KEYCODE_VOLUME_UP -> {
                    if (event.repeatCount == 0) readerPageTurn?.invoke(false)
                    return true
                }
            }
        }
        return super.onKeyDown(keyCode, event)
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        CrashReport.install(applicationContext)
        val repo = OfflineRepository(applicationContext)

        // Paint the window with the saved page colour before Compose's first
        // frame, so opening in Sepia or Dark does not flash a white window.
        val savedTheme = repo.getTheme()
        val systemIsDark = (resources.configuration.uiMode and Configuration.UI_MODE_NIGHT_MASK) ==
            Configuration.UI_MODE_NIGHT_YES
        val pageTheme = resolveReadingTheme(savedTheme, systemIsDark)
        window.setBackgroundDrawable(
            ColorDrawable(granthaColorScheme(pageTheme, repo.getSepiaWarmth()).background.toArgb())
        )

        setContent {
            val scope = rememberCoroutineScope()
            val catalog = remember { repo.loadCatalog() }
            // How far every book has been read, for the bars in the library.
            var bookProgress by remember(catalog) {
                mutableStateOf(repo.getAllBookProgress(catalog))
            }
            var bookmarks by remember { mutableStateOf(repo.getBookmarks()) }
            var lastRead by remember { mutableStateOf(repo.getLastRead()) }
            var fontSize by remember { mutableFloatStateOf(repo.getFontSize()) }
            var sepiaWarmth by remember { mutableFloatStateOf(repo.getSepiaWarmth()) }
            var lineSpacing by remember { mutableFloatStateOf(repo.getLineSpacing()) }
            var readingTheme by remember { mutableStateOf(repo.getTheme()) }
            var uiLanguage by remember {
                mutableStateOf(if (repo.getUiLanguage() == "en") UiLanguage.EN else UiLanguage.SA)
            }
            var tapZonesEnabled by remember { mutableStateOf(repo.getTapZonesEnabled()) }
            var hapticsEnabled by remember { mutableStateOf(repo.getHapticsEnabled()) }
            var uiScale by remember { mutableFloatStateOf(repo.getUiScale()) }
            // The page's face: the bundled serif, or the device's own Devanagari.
            var granthaFont by remember { mutableStateOf(repo.getGranthaFont()) }
            var pageAnimationEnabled by remember { mutableStateOf(repo.getPageAnimation()) }
            var volumeKeysEnabled by remember { mutableStateOf(repo.getVolumeKeysEnabled()) }
            var keepScreenOn by remember { mutableStateOf(repo.getKeepScreenOn()) }
            var hideTopBar by remember { mutableStateOf(repo.getHideTopBar()) }
            var landscapeHideTopBar by remember { mutableStateOf(repo.getLandscapeHideTopBar()) }
            var autoHideSeconds by remember { mutableIntStateOf(repo.getAutoHideSeconds()) }
            var orientationLock by remember { mutableStateOf(repo.getOrientationLock()) }
            // Reader-only sensor override (rotate flyover): taps in the
            // portrait-locked reader let it follow the sensor until the
            // grantha is left. Never persisted.
            var readerSensorOverride by remember { mutableStateOf(false) }
            // Sideways-device signal for the reader: raw accelerometer
            // (OrientationEventListener silently never fires on some
            // devices), with hysteresis so diagonal reading holds do not
            // flip the page: enter landscape only on a clearly-sideways
            // hold (>~65deg from upright, sustained 700ms), leave only on
            // a clearly-upright hold (<~40deg, sustained 250ms); angles in
            // between keep the last state. Flat-on-table readings (tiny
            // in-plane gravity) are ignored.
            // Plain remember, NOT rememberSaveable: the manifest declares
            // configChanges for orientation/screenSize, so rotation never
            // recreates the activity and these survive it naturally.
            // Saveable would instead restore stale state across sessions
            // (e.g. sustained=true from a sideways session forcing
            // landscape on the next upright entry).
            var sustainedSideways by remember { mutableStateOf(false) }
            var deviceSideways by remember { mutableStateOf(false) }
            var sidewaysStrong by remember { mutableStateOf(false) }
            var uprightStrong by remember { mutableStateOf(false) }
            DisposableEffect(Unit) {
                val sensorManager =
                    this@MainActivity.getSystemService(Context.SENSOR_SERVICE) as SensorManager
                val accelerometer = sensorManager.getDefaultSensor(Sensor.TYPE_ACCELEROMETER)
                val listener = object : SensorEventListener {
                    override fun onSensorChanged(event: SensorEvent) {
                        val x = event.values[0]
                        val y = event.values[1]
                        if (kotlin.math.hypot(x, y) <= 3f) return
                        val ax = kotlin.math.abs(x)
                        val ay = kotlin.math.abs(y)
                        deviceSideways = ax > ay
                        sidewaysStrong = ax > 1.43f * ay
                        uprightStrong = ay > 1.2f * ax
                    }
                    override fun onAccuracyChanged(sensor: Sensor?, accuracy: Int) = Unit
                }
                if (accelerometer != null) {
                    sensorManager.registerListener(listener, accelerometer, SensorManager.SENSOR_DELAY_UI)
                }
                onDispose { sensorManager.unregisterListener(listener) }
            }
            // Hysteresis with asymmetric holds: enter landscape only on a
            // clearly-sideways hold (>~55deg, 600ms), leave only on a
            // clearly-upright hold (<~40deg, 250ms); diagonal angles in
            // between change nothing. The upright branch also auto-returns
            // a Portrait-lock tap override (button entry in ReaderScreen).
            LaunchedEffect(sidewaysStrong, uprightStrong) {
                when {
                    sidewaysStrong -> {
                        delay(600)
                        sustainedSideways = true
                    }
                    uprightStrong -> {
                        delay(250)
                        sustainedSideways = false
                        readerSensorOverride = false
                    }
                }
            }
            var brightness by remember { mutableFloatStateOf(repo.getBrightness()) }
            // Auto (the default) follows the device's light or dark mode.
            val effectiveTheme = resolveReadingTheme(readingTheme, isSystemInDarkTheme())

            val colorScheme = granthaColorScheme(effectiveTheme, sepiaWarmth)

            val view = LocalView.current
            if (!view.isInEditMode) {
                SideEffect {
                    val window = view.context.findActivity()?.window ?: return@SideEffect
                    // The window stays behind the sheets and in the recents
                    // thumbnail, so it follows the page colour, not the chrome.
                    window.setBackgroundDrawable(
                        ColorDrawable(colorScheme.background.toArgb())
                    )
                    @Suppress("DEPRECATION")
                    window.statusBarColor = colorScheme.surface.toArgb()
                    @Suppress("DEPRECATION")
                    window.navigationBarColor = colorScheme.surface.toArgb()
                    val isLight = effectiveTheme != ReadingTheme.DARK
                    WindowCompat.getInsetsController(window, view).apply {
                        isAppearanceLightStatusBars = isLight
                        isAppearanceLightNavigationBars = isLight
                    }
                }
            }

            CompositionLocalProvider(
                LocalUiLanguage provides uiLanguage,
                // The chrome follows the typeface the reader chose, so the
                // library, the headings and the page never show two scripts.
                LocalScriptureFamily provides scriptureFamily(granthaFont)
            ) {
                MaterialTheme(
                    colorScheme = colorScheme,
                    typography = granthaTypography(
                        family = scriptureFamily(granthaFont),
                        scale = uiScale
                    )
                ) {
                // The library keeps its tab, its query and the answer to it, so a
                // grantha opened from a result returns to that same answer.
                var libraryTab by remember { mutableStateOf(LibraryTab.LIBRARY) }
                var libraryQuery by remember { mutableStateOf("") }
                var libraryHits by remember { mutableStateOf<List<GlobalSearchHit>>(emptyList()) }
                var libraryHitsQuery by remember { mutableStateOf("") }

                var activeBook by remember { mutableStateOf<ScriptureBook?>(null) }
                var activeBookFile by rememberSaveable { mutableStateOf<String?>(null) }
                var initialChapter by rememberSaveable { mutableStateOf(1) }
                var initialEntryId by rememberSaveable { mutableStateOf<String?>(null) }
                var initialHighlightQuery by rememberSaveable { mutableStateOf<String?>(null) }
                var initialTeekaId by rememberSaveable { mutableStateOf<String?>(null) }
                var isLoadingBook by remember { mutableStateOf(false) }

                // Restore the open book after a configuration change (for example
                // when the orientation lock is switched while reading).
                LaunchedEffect(Unit) {
                    val file = activeBookFile ?: return@LaunchedEffect
                    if (activeBook != null) return@LaunchedEffect
                    isLoadingBook = true
                    val loaded = withContext(Dispatchers.IO) { repo.loadBook(file) }
                    if (loaded != null) activeBook = loaded
                    isLoadingBook = false
                }

                BackHandler(enabled = activeBook != null) {
                    activeBook = null
                    activeBookFile = null
                }

                // Opening a grantha from anywhere: the library, or a hit in
                // another grantha while reading one.
                val openBook: (CatalogItem, Int, String?, String?, String?) -> Unit =
                    { item, chapterNum, entryId, highlightQuery, teekaId ->
                        if (!isLoadingBook) {
                            isLoadingBook = true
                            scope.launch {
                                val loaded = withContext(Dispatchers.IO) { repo.loadBook(item.file) }
                                if (loaded != null) {
                                    initialChapter = chapterNum
                                    initialEntryId = entryId
                                    initialHighlightQuery = highlightQuery
                                    initialTeekaId = teekaId
                                    activeBookFile = item.file
                                    activeBook = loaded
                                }
                                isLoadingBook = false
                            }
                        }
                    }

                Box(modifier = Modifier.fillMaxSize()) {
                    val currentBook = activeBook
                    // Read during composition so writes to these re-run the
                    // SideEffect below. Reads that live only inside the
                    // SideEffect lambda do NOT subscribe: sustainedSideways
                    // has no other composition reader, so without this the
                    // orientation applied stale values at unrelated
                    // recompositions (the Auto flip-back/inversion bug).
                    val sustainedNow = sustainedSideways
                    val overrideNow = readerSensorOverride
                    val lockNow = orientationLock

                    // Window state: brightness applies everywhere (so the home
                    // Display sheet works); the rest is reader-only.
                    SideEffect {
                        isReading = currentBook != null
                        readerPageTurnEnabled = volumeKeysEnabled
                        val window = view.context.findActivity()?.window ?: return@SideEffect
                        val attrs = window.attributes
                        val targetBrightness = if (brightness in 0f..1f) {
                            brightness
                        } else {
                            WindowManager.LayoutParams.BRIGHTNESS_OVERRIDE_NONE
                        }
                        if (attrs.screenBrightness != targetBrightness) {
                            attrs.screenBrightness = targetBrightness
                            window.attributes = attrs
                        }
                        if (currentBook != null) {
                            if (keepScreenOn) {
                                window.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
                            } else {
                                window.clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
                            }
                            // The flyover override forces LANDSCAPE outright: with
                            // the system rotation locked, UNSPECIFIED (sensor)
                            // would still obey the system lock and stay portrait.
                            requestedOrientation = when (lockNow) {
                                OrientationLock.AUTO ->
                                    if (sustainedNow) {
                                        ActivityInfo.SCREEN_ORIENTATION_LANDSCAPE
                                    } else {
                                        ActivityInfo.SCREEN_ORIENTATION_UNSPECIFIED
                                    }
                                OrientationLock.PORTRAIT ->
                                    if (overrideNow) {
                                        ActivityInfo.SCREEN_ORIENTATION_LANDSCAPE
                                    } else {
                                        ActivityInfo.SCREEN_ORIENTATION_PORTRAIT
                                    }
                                OrientationLock.LANDSCAPE -> ActivityInfo.SCREEN_ORIENTATION_LANDSCAPE
                            }
                            val controller = WindowCompat.getInsetsController(window, view)
                            controller.systemBarsBehavior =
                                WindowInsetsControllerCompat.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE
                            controller.hide(WindowInsetsCompat.Type.systemBars())
                        } else {
                            if (readerSensorOverride) readerSensorOverride = false
                            window.clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
                            requestedOrientation = ActivityInfo.SCREEN_ORIENTATION_UNSPECIFIED
                            WindowCompat.getInsetsController(window, view)
                                .show(WindowInsetsCompat.Type.systemBars())
                        }
                    }

                    if (currentBook == null) {
                        LibraryScreen(
                            catalog = catalog,
                            bookmarks = bookmarks,
                            lastRead = lastRead,
                            readingTheme = readingTheme,
                            sepiaWarmth = sepiaWarmth,
                            fontSize = fontSize,
                            lineSpacing = lineSpacing,
                            uiLanguage = uiLanguage,
                            onUiLanguageChanged = { lang ->
                                uiLanguage = lang
                                repo.saveUiLanguage(lang.code)
                            },
                            uiScale = uiScale,
                            onUiScaleChanged = { scale ->
                                uiScale = scale
                                repo.saveUiScale(scale)
                            },
                            tapZonesEnabled = tapZonesEnabled,
                            onTapZonesEnabledChanged = { enabled ->
                                tapZonesEnabled = enabled
                                repo.saveTapZonesEnabled(enabled)
                            },
                            hapticsEnabled = hapticsEnabled,
                            onHapticsEnabledChanged = { enabled ->
                                hapticsEnabled = enabled
                                repo.saveHapticsEnabled(enabled)
                            },
                            pageAnimationEnabled = pageAnimationEnabled,
                            onPageAnimationEnabledChanged = { enabled ->
                                pageAnimationEnabled = enabled
                                repo.savePageAnimation(enabled)
                            },
                            volumeKeysEnabled = volumeKeysEnabled,
                            onVolumeKeysEnabledChanged = { enabled ->
                                volumeKeysEnabled = enabled
                                repo.saveVolumeKeysEnabled(enabled)
                            },
                            keepScreenOn = keepScreenOn,
                            onKeepScreenOnChanged = { enabled ->
                                keepScreenOn = enabled
                                repo.saveKeepScreenOn(enabled)
                            },
                            hideTopBar = hideTopBar,
                            onHideTopBarChanged = { hide ->
                                hideTopBar = hide
                                repo.saveHideTopBar(hide)
                            },
                            landscapeHideTopBar = landscapeHideTopBar,
                            onLandscapeHideTopBarChanged = { hide ->
                                landscapeHideTopBar = hide
                                repo.saveLandscapeHideTopBar(hide)
                            },
                            autoHideSeconds = autoHideSeconds,
                            onAutoHideSecondsChanged = { seconds ->
                                autoHideSeconds = seconds
                                repo.saveAutoHideSeconds(seconds)
                            },
                            orientationLock = orientationLock,
                            onOrientationLockChanged = { mode ->
                                orientationLock = mode
                                repo.saveOrientationLock(mode)
                            },
                            brightness = brightness,
                            onBrightnessChanged = { value ->
                                brightness = value
                                repo.saveBrightness(value)
                            },
                            initialShowOnboarding = !repo.hasCompletedOnboarding(),
                            onOnboardingCompleted = { repo.markOnboardingCompleted() },
                            onThemeChanged = { theme ->
                                readingTheme = theme
                                repo.saveTheme(theme)
                            },
                            onSepiaWarmthChanged = { warmth ->
                                sepiaWarmth = warmth
                                repo.saveSepiaWarmth(warmth)
                            },
                            onFontSizeChanged = { size ->
                                fontSize = size
                                repo.saveFontSize(size)
                            },
                            onLineSpacingChanged = { spacing ->
                                lineSpacing = spacing
                                repo.saveLineSpacing(spacing)
                            },
                            onRemoveBookmark = { bm ->
                                bookmarks = repo.toggleBookmark(bm)
                            },
                            onSearchAll = { query ->
                                withContext(Dispatchers.IO) {
                                    repo.searchAllBooks(catalog, query)
                                }
                            },
                            onOpenBook = openBook,
                            tab = libraryTab,
                            onTabChanged = { libraryTab = it },
                            query = libraryQuery,
                            onQueryChanged = { libraryQuery = it },
                            hits = libraryHits,
                            hitsQuery = libraryHitsQuery,
                            onHitsLoaded = { q, found ->
                                libraryHitsQuery = q
                                libraryHits = found
                            },
                            granthaFont = granthaFont,
                            onGranthaFontChanged = { on ->
                                granthaFont = on
                                repo.saveGranthaFont(on)
                            },
                            bookProgress = bookProgress
                        )
                    } else {
                        ReaderScreen(
                            book = currentBook,
                            initialChapter = initialChapter,
                            initialEntryId = initialEntryId,
                            initialHighlightQuery = initialHighlightQuery,
                            initialTeekaId = initialTeekaId,
                            fontSize = fontSize,
                            sepiaWarmth = sepiaWarmth,
                            lineSpacing = lineSpacing,
                            readingTheme = readingTheme,
                            uiLanguage = uiLanguage,
                            onUiLanguageChanged = { lang ->
                                uiLanguage = lang
                                repo.saveUiLanguage(lang.code)
                            },
                            uiScale = uiScale,
                            onUiScaleChanged = { scale ->
                                uiScale = scale
                                repo.saveUiScale(scale)
                            },
                            granthaFont = granthaFont,
                            onGranthaFontChanged = { on ->
                                granthaFont = on
                                repo.saveGranthaFont(on)
                            },
                            bookmarks = bookmarks,
                            onBack = {
                                activeBook = null
                                activeBookFile = null
                            },
                            onChapterChanged = { ch ->
                                initialChapter = ch
                            },
                            onPositionChanged = { ch, entryId ->
                                repo.saveLastRead(currentBook.id, ch, entryId)
                                lastRead = LastReadPosition(currentBook.id, ch, entryId)
                            },
                            onProgressChanged = { chapter, entryId, percent, heading ->
                                repo.saveBookProgress(currentBook.id, chapter, entryId, percent, heading)
                                bookProgress = bookProgress + (currentBook.id to BookProgress(
                                    chapter = chapter,
                                    entryId = entryId,
                                    percent = percent,
                                    heading = heading
                                ))
                            },
                            onFontSizeChanged = { size ->
                                fontSize = size
                                repo.saveFontSize(size)
                            },
                            onSepiaWarmthChanged = { warmth ->
                                sepiaWarmth = warmth
                                repo.saveSepiaWarmth(warmth)
                            },
                            onLineSpacingChanged = { spacing ->
                                lineSpacing = spacing
                                repo.saveLineSpacing(spacing)
                            },
                            onThemeChanged = { theme ->
                                readingTheme = theme
                                repo.saveTheme(theme)
                            },
                            onToggleBookmark = { bm ->
                                bookmarks = repo.toggleBookmark(bm)
                            },
                            tapZonesEnabled = tapZonesEnabled,
                            onTapZonesEnabledChanged = { enabled ->
                                tapZonesEnabled = enabled
                                repo.saveTapZonesEnabled(enabled)
                            },
                            hapticsEnabled = hapticsEnabled,
                            onHapticsEnabledChanged = { enabled ->
                                hapticsEnabled = enabled
                                repo.saveHapticsEnabled(enabled)
                            },
                            pageAnimationEnabled = pageAnimationEnabled,
                            onPageAnimationEnabledChanged = { enabled ->
                                pageAnimationEnabled = enabled
                                repo.savePageAnimation(enabled)
                            },
                            volumeKeysEnabled = volumeKeysEnabled,
                            onVolumeKeysEnabledChanged = { enabled ->
                                volumeKeysEnabled = enabled
                                repo.saveVolumeKeysEnabled(enabled)
                            },
                            keepScreenOn = keepScreenOn,
                            onKeepScreenOnChanged = { enabled ->
                                keepScreenOn = enabled
                                repo.saveKeepScreenOn(enabled)
                            },
                            hideTopBar = hideTopBar,
                            onHideTopBarChanged = { hide ->
                                hideTopBar = hide
                                repo.saveHideTopBar(hide)
                            },
                            landscapeHideTopBar = landscapeHideTopBar,
                            onLandscapeHideTopBarChanged = { hide ->
                                landscapeHideTopBar = hide
                                repo.saveLandscapeHideTopBar(hide)
                            },
                            autoHideSeconds = autoHideSeconds,
                            onAutoHideSecondsChanged = { seconds ->
                                autoHideSeconds = seconds
                                repo.saveAutoHideSeconds(seconds)
                            },
                            orientationLock = orientationLock,
                            onOrientationLockChanged = { mode ->
                                orientationLock = mode
                                repo.saveOrientationLock(mode)
                            },
                            readerSensorOverride = readerSensorOverride,
                            deviceSideways = deviceSideways,
                            onReaderSensorOverride = { readerSensorOverride = it },
                            brightness = brightness,
                            onBrightnessChanged = { value ->
                                brightness = value
                                repo.saveBrightness(value)
                            },
                            onPageTurnHandlerChanged = { handler ->
                                readerPageTurn = handler
                            },
                            onSearchAll = { query ->
                                withContext(Dispatchers.IO) {
                                    repo.searchAllBooks(catalog, query)
                                }
                            },
                            onOpenBook = openBook
                        )
                    }

                    if (isLoadingBook) {
                        Box(
                            modifier = Modifier
                                .fillMaxSize()
                                .background(MaterialTheme.colorScheme.onSurface.copy(alpha = 0.08f))
                                .clickable(enabled = false) {},
                            contentAlignment = Alignment.Center
                        ) {
                            CircularProgressIndicator()
                        }
                    }
                }
            }
        }
    }
}
}

private fun Context.findActivity(): Activity? {
    var context: Context = this
    while (context is ContextWrapper) {
        if (context is Activity) return context
        context = context.baseContext
    }
    return null
}


