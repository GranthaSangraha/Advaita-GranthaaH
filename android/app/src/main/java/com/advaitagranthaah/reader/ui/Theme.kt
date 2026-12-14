package com.advaitagranthaah.reader.ui

import androidx.compose.material3.ColorScheme
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.TopAppBarDefaults
import androidx.compose.material3.Typography
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.remember
import androidx.compose.runtime.staticCompositionLocalOf
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.lerp
import androidx.compose.ui.graphics.luminance
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.text.AnnotatedString
import androidx.compose.ui.text.PlatformTextStyle
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.Font
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.rememberTextMeasurer
import com.advaitagranthaah.reader.R
import androidx.compose.ui.text.style.Hyphens
import androidx.compose.ui.text.style.LineHeightStyle
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.isSpecified
import androidx.compose.ui.unit.sp
import com.advaitagranthaah.reader.model.ReadingTheme

/**
 * The scripture's two faces: the bundled Eczar serif, and the device's own
 * Devanagari.
 *
 * Eczar is the page's face by default — a serif drawn for both Devanagari and
 * Latin, with the four weights the reader needs (Regular 400, Medium 500,
 * SemiBold 600 for the mūla, Bold 700). It keeps the classical visarga: the
 * head-line stops above the two dots instead of running through them, which
 * Noto Serif Devanagari did. The reader who prefers the phone's own face
 * switches to it in one tap.
 */
val GranthaSerifFamily: FontFamily = FontFamily(
    Font(R.font.eczar_regular, FontWeight.Normal),
    Font(R.font.eczar_medium, FontWeight.Medium),
    Font(R.font.eczar_semibold, FontWeight.SemiBold),
    Font(R.font.eczar_bold, FontWeight.Bold)
)
val DeviceSerifFamily: FontFamily = FontFamily.Default

/** The reading face the reader chose: the bundled serif, or the device's own. */
fun scriptureFamily(granthaSerif: Boolean): FontFamily =
    if (granthaSerif) GranthaSerifFamily else DeviceSerifFamily

/**
 * The face the reader chose, for the chrome's own Devanagari labels — the
 * navigator's letters and numbers, the section names. They follow the page so
 * the script does not change face between the text and the marks around it.
 */
val LocalScriptureFamily = staticCompositionLocalOf { GranthaSerifFamily }

/** The page's face until a caller says otherwise. */
val ScriptureFontFamily: FontFamily = GranthaSerifFamily

private val DevanagariPlatformStyle = PlatformTextStyle(includeFontPadding = true)
private val DevanagariLineHeightStyle = LineHeightStyle(
    alignment = LineHeightStyle.Alignment.Center,
    trim = LineHeightStyle.Trim.None
)

private fun TextStyle.withDevanagariMetrics(): TextStyle = copy(
    platformStyle = DevanagariPlatformStyle,
    lineHeightStyle = DevanagariLineHeightStyle
)

private val BaseTypography = Typography()

/**
 * The whole interface in the face the reader chose.
 *
 * Display, headline, title, body and label slots all take [family], so the
 * choice changes the library, the headings and the page together. Before
 * 2026-12-14 the headings were pinned to the bundled serif while only the body
 * followed the setting, and a reader on the device face saw two scripts.
 */
fun granthaTypography(
    family: FontFamily = ScriptureFontFamily,
    scale: Float = 1f
): Typography = Typography(
    displayLarge = BaseTypography.displayLarge.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    displayMedium = BaseTypography.displayMedium.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    displaySmall = BaseTypography.displaySmall.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    headlineLarge = BaseTypography.headlineLarge.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    headlineMedium = BaseTypography.headlineMedium.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    headlineSmall = BaseTypography.headlineSmall.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    titleLarge = BaseTypography.titleLarge.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    titleMedium = BaseTypography.titleMedium.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    titleSmall = BaseTypography.titleSmall.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    bodyLarge = BaseTypography.bodyLarge.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    bodyMedium = BaseTypography.bodyMedium.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    bodySmall = BaseTypography.bodySmall.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    labelLarge = BaseTypography.labelLarge.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    labelMedium = BaseTypography.labelMedium.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale),
    labelSmall = BaseTypography.labelSmall.withDevanagariMetrics().copy(fontFamily = family).uiScaled(scale)
)

/**
 * The height a two-line top app bar needs so neither line is clipped.
 *
 * Material's bar has a standard 64 dp height and clips whatever does not fit.
 * The bundled serif (Eczar) draws taller ascenders and descenders than the
 * phone's own Devanagari, so the second line of the library bar — the grantha
 * count — lost its lower half when "Grantha serif" was chosen (2026-12-14).
 * The two lines are measured here with the same text engine the bar lays them
 * out with, so the bar grows only as much as the chosen face and the reader's
 * interface scale need; on the device face it stays at the standard height.
 */
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun twoLineTopBarHeight(
    title: String,
    titleStyle: TextStyle,
    subtitle: String,
    subtitleStyle: TextStyle,
    padding: Dp = 4.dp
): Dp {
    val measurer = rememberTextMeasurer()
    val density = LocalDensity.current
    val textHeight = remember(measurer, title, titleStyle, subtitle, subtitleStyle) {
        measurer.measure(AnnotatedString(title), titleStyle, maxLines = 1).size.height +
            measurer.measure(AnnotatedString(subtitle), subtitleStyle, maxLines = 1).size.height
    }
    return with(density) {
        maxOf(TopAppBarDefaults.TopAppBarExpandedHeight, textHeight.toDp() + padding)
    }
}

/** The three layers of a verse, sized from the reader's text-size setting. */
fun scriptureMoolaStyle(
    size: Float,
    lineSpacing: Float,
    family: FontFamily = ScriptureFontFamily
): TextStyle = TextStyle(
    fontFamily = family,
    fontWeight = FontWeight.SemiBold,
    fontSize = (size + 1f).sp,
    lineHeight = (size * lineSpacing).sp,
    // The zero-width spaces the reader puts inside a long compound are break
    // opportunities; the page draws the hyphen at the break.
    hyphens = Hyphens.Auto
).withDevanagariMetrics()

fun scriptureProseStyle(
    size: Float,
    lineSpacing: Float,
    weight: FontWeight = FontWeight.Normal,
    family: FontFamily = ScriptureFontFamily
): TextStyle =
    TextStyle(
        fontFamily = family,
        fontWeight = weight,
        fontSize = size.sp,
        lineHeight = (size * lineSpacing).sp,
        hyphens = Hyphens.Auto
    ).withDevanagariMetrics()

fun scriptureTeekaStyle(
    size: Float,
    lineSpacing: Float,
    family: FontFamily = ScriptureFontFamily
): TextStyle = TextStyle(
    fontFamily = family,
    fontWeight = FontWeight.Normal,
    fontSize = (size - 1f).sp,
    lineHeight = (size * (lineSpacing - 0.05f)).sp,
    hyphens = Hyphens.Auto
).withDevanagariMetrics()

/** Page and chrome colours for a reading theme, tuned by the sepia warmth. */
data class ReadingPalette(
    val page: Color,
    val surface: Color,
    val text: Color,
    val accent: Color,
    val muted: Color,
    val outline: Color
)

fun readingPalette(theme: ReadingTheme, sepiaWarmth: Float): ReadingPalette {
    val scheme = granthaColorScheme(theme, sepiaWarmth)
    return ReadingPalette(
        page = scheme.background,
        surface = scheme.surface,
        text = scheme.onSurface,
        accent = scheme.primary,
        muted = scheme.onSurfaceVariant,
        outline = scheme.outline
    )
}

/**
 * Auto follows the device: this is the only place that decides, so the page,
 * the chrome and the starting window cannot disagree. Everything else takes an
 * already-resolved theme, because [granthaColorScheme] reads SYSTEM as light.
 */
fun resolveReadingTheme(theme: ReadingTheme, systemIsDark: Boolean): ReadingTheme =
    if (theme != ReadingTheme.SYSTEM) {
        theme
    } else if (systemIsDark) {
        ReadingTheme.DARK
    } else {
        ReadingTheme.LIGHT
    }

/**
 * Material colour scheme for a reading theme. Kept here rather than in the
 * activity so the reader, the sheet and the library share one definition.
 */
fun granthaColorScheme(theme: ReadingTheme, sepiaWarmth: Float): ColorScheme = when (theme) {
    ReadingTheme.SYSTEM, ReadingTheme.LIGHT -> lightColorScheme(
        primary = Color(0xFF7B3F00),
        onPrimary = Color.White,
        primaryContainer = Color(0xFFF5E6D3),
        onPrimaryContainer = Color(0xFF3E1F05),
        secondaryContainer = Color(0xFFEDE4D8),
        onSecondaryContainer = Color(0xFF1A1C1E),
        background = Color(0xFFF8F9FA),
        onBackground = Color(0xFF1A1C1E),
        surface = Color(0xFFFFFFFF),
        onSurface = Color(0xFF1A1C1E),
        surfaceVariant = Color(0xFFECEEF1),
        onSurfaceVariant = Color(0xFF49454F),
        surfaceContainerLow = Color(0xFFFFFFFF),
        surfaceContainer = Color(0xFFF3F4F6),
        surfaceContainerHigh = Color(0xFFECEEF1)
    )

    ReadingTheme.SEPIA -> {
        val bg = lerp(Color(0xFFF6EFE2), Color(0xFFD3BE97), sepiaWarmth)
        val surf = lerp(Color(0xFFFCF8F0), Color(0xFFDFCCA8), sepiaWarmth)
        val surfHigh = lerp(Color(0xFFEDE4D3), Color(0xFFCBB68E), sepiaWarmth)
        lightColorScheme(
            primary = Color(0xFF8B4513),
            onPrimary = Color.White,
            primaryContainer = lerp(Color(0xFFF3E2C7), Color(0xFFD8BE92), sepiaWarmth),
            onPrimaryContainer = Color(0xFF3E1F05),
            secondaryContainer = lerp(Color(0xFFEBD9BD), Color(0xFFCDB489), sepiaWarmth),
            onSecondaryContainer = Color(0xFF2B2118),
            background = bg,
            onBackground = Color(0xFF2B2118),
            surface = surf,
            onSurface = Color(0xFF2B2118),
            surfaceVariant = surfHigh,
            onSurfaceVariant = Color(0xFF5D4B3B),
            surfaceContainerLow = surf,
            surfaceContainer = surf,
            surfaceContainerHigh = surfHigh,
            outline = Color(0xFF9C8671)
        )
    }

    ReadingTheme.DARK -> darkColorScheme(
        primary = Color(0xFFE0A96D),
        onPrimary = Color(0xFF2B1700),
        primaryContainer = Color(0xFF4A2E14),
        onPrimaryContainer = Color(0xFFF5DEC3),
        secondaryContainer = Color(0xFF35281C),
        onSecondaryContainer = Color(0xFFE6E1D6),
        background = Color(0xFF121212),
        onBackground = Color(0xFFE6E1D6),
        surface = Color(0xFF1E1E1E),
        onSurface = Color(0xFFE6E1D6),
        surfaceVariant = Color(0xFF2A2A2A),
        onSurfaceVariant = Color(0xFFB8B0A2),
        surfaceContainerLow = Color(0xFF1A1A1A),
        surfaceContainer = Color(0xFF1E1E1E),
        surfaceContainerHigh = Color(0xFF282828),
        outline = Color(0xFF5A534A)
    )
}

/**
 * A collection's accent, lifted on a dark page so a glyph or a count stays
 * legible. The accents themselves are ink colours, chosen for paper.
 */
fun readableAccent(accent: Color, scheme: ColorScheme): Color =
    if (scheme.background.luminance() < 0.5f) {
        lerp(accent, Color.White, 0.55f)
    } else {
        accent
    }

/**
 * The same style at a larger size. Every label, chip and heading grows with its
 * line height, and the labels that would have cut off on one line wrap onto two.
 */
private fun TextStyle.uiScaled(scale: Float): TextStyle =
    if (scale == 1f) {
        this
    } else {
        copy(
            fontSize = (fontSize.value * scale).sp,
            lineHeight = if (lineHeight.isSpecified) (lineHeight.value * scale).sp else lineHeight
        )
    }

/** One spacing scale for bars, sheets and lists. */
object GranthaSpacing {
    val hairline = 1.dp
    val xs = 4.dp
    val sm = 8.dp
    val md = 12.dp
    val lg = 16.dp
    val xl = 24.dp
    val xxl = 32.dp

    /** Material's minimum interactive size; every touch target honours it. */
    val minTouch = 48.dp
}
