package com.advaitagranthaah.reader.ui

import androidx.compose.material3.ColorScheme
import androidx.compose.material3.Typography
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.lerp
import androidx.compose.ui.graphics.luminance
import androidx.compose.ui.text.PlatformTextStyle
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.Font
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import com.advaitagranthaah.reader.R
import androidx.compose.ui.text.style.Hyphens
import androidx.compose.ui.text.style.LineHeightStyle
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.isSpecified
import androidx.compose.ui.unit.sp
import com.advaitagranthaah.reader.model.ReadingTheme

/**
 * The scripture's two faces: the bundled Noto Serif Devanagari, and the device's
 * own Devanagari.
 *
 * The serif is the page's face by default — it is drawn for Sanskrit, with the
 * weights the reader needs (Regular 400, Medium 500, SemiBold 600 for the mūla,
 * Bold 700) — and the reader who prefers the phone's own face switches to it in
 * one tap. The chrome and the labels stay in the device's face either way, so
 * only the scripture changes.
 */
val GranthaSerifFamily: FontFamily = FontFamily(
    Font(R.font.noto_serif_devanagari_regular, FontWeight.Normal),
    Font(R.font.noto_serif_devanagari_medium, FontWeight.Medium),
    Font(R.font.noto_serif_devanagari_semibold, FontWeight.SemiBold),
    Font(R.font.noto_serif_devanagari_bold, FontWeight.Bold)
)
val DeviceSerifFamily: FontFamily = FontFamily.Default

/** The reading face the reader chose: the bundled serif, or the device's own. */
fun scriptureFamily(granthaSerif: Boolean): FontFamily =
    if (granthaSerif) GranthaSerifFamily else DeviceSerifFamily

/** The chrome's own face: the device's Devanagari, for body text and labels. */
val UiFontFamily: FontFamily = FontFamily.Default
/**
 * Titles, headings and the scripture are set in the bundled serif.
 *
 * The device's Devanagari is fine for labels, but at display sizes its bold
 * draws the stacked conjunct द्भ in श्रीमद्भगवद्गीता with a noticeably thinner
 * stem than the letters around it. The bundled bold has a real द्भ conjunct
 * (U+0926 U+094D U+092D shapes to one glyph), so headings keep one weight.
 */
val HeadingFontFamily: FontFamily = GranthaSerifFamily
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

/** Material type scale with Devanagari line metrics, headings in the serif. */
/**
 * The whole interface, in whichever face the reader chose: the device's own
 * (the default, so the app reads like the phone) or the bundled serif. A
 * label, a chip and a heading are set in the same face as the page, so the
 * script looks the same everywhere instead of only in the body text.
 *
 * Headings are the exception: the display, headline and title slots are always
 * set in the bundled serif ([HeadingFontFamily]), whatever the reading face, so
 * a grantha's name keeps the full weight of its conjuncts on every device.
 */
fun granthaTypography(
    uiFamily: FontFamily = UiFontFamily,
    headingFamily: FontFamily = HeadingFontFamily,
    scale: Float = 1f
): Typography = Typography(
    displayLarge = BaseTypography.displayLarge.withDevanagariMetrics().copy(fontFamily = headingFamily).uiScaled(scale),
    displayMedium = BaseTypography.displayMedium.withDevanagariMetrics().copy(fontFamily = headingFamily).uiScaled(scale),
    displaySmall = BaseTypography.displaySmall.withDevanagariMetrics().copy(fontFamily = headingFamily).uiScaled(scale),
    headlineLarge = BaseTypography.headlineLarge.withDevanagariMetrics().copy(fontFamily = headingFamily).uiScaled(scale),
    headlineMedium = BaseTypography.headlineMedium.withDevanagariMetrics().copy(fontFamily = headingFamily).uiScaled(scale),
    headlineSmall = BaseTypography.headlineSmall.withDevanagariMetrics().copy(fontFamily = headingFamily).uiScaled(scale),
    titleLarge = BaseTypography.titleLarge.withDevanagariMetrics().copy(fontFamily = headingFamily).uiScaled(scale),
    titleMedium = BaseTypography.titleMedium.withDevanagariMetrics().copy(fontFamily = headingFamily).uiScaled(scale),
    titleSmall = BaseTypography.titleSmall.withDevanagariMetrics().copy(fontFamily = headingFamily).uiScaled(scale),
    bodyLarge = BaseTypography.bodyLarge.withDevanagariMetrics().copy(fontFamily = uiFamily).uiScaled(scale),
    bodyMedium = BaseTypography.bodyMedium.withDevanagariMetrics().copy(fontFamily = uiFamily).uiScaled(scale),
    bodySmall = BaseTypography.bodySmall.withDevanagariMetrics().copy(fontFamily = uiFamily).uiScaled(scale),
    labelLarge = BaseTypography.labelLarge.withDevanagariMetrics().copy(fontFamily = uiFamily).uiScaled(scale),
    labelMedium = BaseTypography.labelMedium.withDevanagariMetrics().copy(fontFamily = uiFamily).uiScaled(scale),
    labelSmall = BaseTypography.labelSmall.withDevanagariMetrics().copy(fontFamily = uiFamily).uiScaled(scale)
)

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
