package com.advaitagranthaah.reader.ui

import androidx.compose.foundation.ExperimentalFoundationApi
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.foundation.combinedClickable
import androidx.compose.foundation.gestures.awaitEachGesture
import androidx.compose.foundation.gestures.awaitFirstDown
import androidx.compose.foundation.gestures.detectTapGestures
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.ArrowDownward
import androidx.compose.material.icons.filled.ArrowUpward
import androidx.compose.material.icons.filled.Bookmark
import androidx.compose.material.icons.filled.BookmarkBorder
import androidx.compose.material.icons.filled.ContentCopy
import androidx.compose.material.icons.filled.ExpandLess
import androidx.compose.material.icons.filled.ExpandMore
import androidx.compose.material.icons.filled.Save
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.draw.drawWithContent
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.hapticfeedback.HapticFeedbackType
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.input.pointer.positionChange
import androidx.compose.ui.layout.onGloballyPositioned
import androidx.compose.ui.layout.positionInWindow
import androidx.compose.ui.platform.LocalHapticFeedback
import androidx.compose.ui.text.AnnotatedString
import androidx.compose.ui.text.TextLayoutResult
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.isUnspecified
import androidx.compose.ui.unit.sp
import kotlin.math.abs
import com.advaitagranthaah.reader.model.TeekaOption
import com.advaitagranthaah.reader.model.VerseEntry

/**
 * One verse, as a page rather than a card: the heading is the only chrome it
 * carries, the moola is set in the bundled serif, and bhashya and teekas hang
 * beneath it. Every other action lives in [VerseActionsSheet], opened by a
 * long press on the heading.
 */
/**
 * One layer of the page, with the hyphen a printed book sets where a line breaks
 * inside a long compound.
 *
 * The platform draws no hyphen of its own for that break, so it is drawn here:
 * wherever a line ends on one of the marks the reader put in a long compound, a
 * short stroke follows the last word, in the text's own colour and just above
 * its baseline. Nothing in the text, the JSON or the database changes — only
 * the page. The stroke is drawn directly, with no text measurer: measuring the
 * hyphen with unconstrained constraints was the crash
 * ("Can't represent a size … in Constraints") seen once on the first search
 * inside a grantha.
 */
@Composable
@OptIn(ExperimentalFoundationApi::class)
private fun ScriptureText(
    text: AnnotatedString,
    style: TextStyle,
    color: Color,
    modifier: Modifier = Modifier,
    anchor: HitAnchor? = null
) {
    // Keyed to the text and style, so a layout from the previous wording is
    // never drawn against the new one while the search answer changes.
    var layout by remember(text, style) { mutableStateOf<TextLayoutResult?>(null) }
    // Where the text stands on the page when it is drawn. The page asks for the
    // line inside the *verse*, so this place and the line's own place in the
    // text are taken together and nothing depends on where the page has scrolled.
    var windowTop by remember(text) { mutableFloatStateOf(0f) }
    if (anchor != null) {
        LaunchedEffect(layout, windowTop, anchor) {
            val result = layout ?: return@LaunchedEffect
            if (result.layoutInput.text.text != text.text) return@LaunchedEffect
            val query = searchable(anchor.query)
            val at = searchable(text.text).indexOf(query, startIndex = 0, ignoreCase = true)
            if (at < 0) return@LaunchedEffect
            val line = result.getLineForOffset(at)
            anchor.lineTop = windowTop + result.getLineTop(line)
            anchor.lineHeight = result.getLineBottom(line) - result.getLineTop(line)
            anchor.lineOffsetInText = result.getLineTop(line)
        }
    }
    Text(
        text = text,
        style = style,
        color = color,
        onTextLayout = { layout = it },
        modifier = (if (anchor != null) {
            modifier.onGloballyPositioned { coords -> windowTop = coords.positionInWindow().y }
        } else {
            modifier
        }).drawWithContent {
            drawContent()
            val result = layout ?: return@drawWithContent
            // A layout still carrying the previous text must not be drawn.
            if (result.layoutInput.text.text != text.text) return@drawWithContent
            val firstBaseline = result.firstBaseline
            if (firstBaseline.isNaN()) return@drawWithContent
            val shown = text.text
            val fontSizePx = if (style.fontSize.isUnspecified) 16.sp.toPx()
                else style.fontSize.toPx()
            for (line in 0 until result.lineCount) {
                val end = result.getLineEnd(line, visibleEnd = true)
                if (!breaksWord(shown, end)) continue
                // Every line has the same height, so its baseline is the first
                // line's, moved down by as many line tops.
                val baseline = result.getLineTop(line) + firstBaseline
                val x = result.getLineRight(line) + 1.dp.toPx()
                val y = baseline - fontSizePx * 0.26f
                drawLine(
                    color = color,
                    start = Offset(x, y),
                    end = Offset(x + fontSizePx * 0.34f, y),
                    strokeWidth = maxOf(fontSizePx * 0.07f, 1f),
                    cap = StrokeCap.Round
                )
            }
        }
    )
}

/** True when a line ends on a break mark inside a long compound. */
/** A line break the corpus took where its own edition did, often right after a
 *  dash, and a blank line: a paragraph the design spaces. Only the break with no
 *  blank line beside it is a space, so the word after a dash is wrapped with the
 *  rest of its sentence instead of standing alone on a short line. */
private val singleLineBreak = Regex("(?<!\n)\n(?!\n)")

private fun singleLines(text: String): String = text.replace(singleLineBreak, " ")

private fun breaksWord(text: String, end: Int): Boolean {
    if (end <= 0 || end >= text.length) return false
    return text[end] in BREAK_MARKS || text[end - 1] in BREAK_MARKS
}

/**
 * The share each column of side-by-side scripture takes, and the strip of the rule
 * that answers a finger. Half and half unless the reader drags the rule.
 */
/** What the reader puts inside a long compound, and where the page prints a hyphen then. */
private const val BREAK_MARKS = "\u200B\u00AD"

private const val MIN_SPLIT = 0.32f
private const val MAX_SPLIT = 0.68f
private val COLUMN_GAP = 14.dp
private val SPLIT_GRIP_ZONE = 36.dp

/**
 * Where the words of an opened search hit stand in its verse, in window
 * coordinates, so the page can move on to that line instead of leaving the
 * reader at the top of a verse whose tika runs on for pages.
 *
 * `layerId` is the tika the words were found in, so the page opens on that
 * text and not on whichever block of the verse happens to hold the word first.
 *
 * The line is filled in by the text that draws it, once it has been laid out.
 */
class HitAnchor(val query: String, val layerId: String = "") {
    var lineTop: Float = Float.NaN
    var lineHeight: Float = 0f

    /// Where the line stands inside the text that draws it. A place inside the
    /// verse, so it does not change however far the page has scrolled.
    var lineOffsetInText: Float = Float.NaN
}

@OptIn(ExperimentalFoundationApi::class)
@Composable
internal fun VerseBlock(
    entry: VerseEntry,
    scriptureFamily: FontFamily = ScriptureFontFamily,
    proseLabelSa: String,
    teekaOptions: List<TeekaOption>,
    enabledTeekas: Set<String>,
    showMoola: Boolean,
    showBhashya: Boolean,
    sideBySide: Boolean,
    foundSnippet: String? = null,
    foundSnippetLayer: String? = null,
    hitAnchor: HitAnchor? = null,
    onJumpToHit: () -> Unit = {},
    splitFraction: Float = 0.5f,
    onSplitFractionChanged: (Float) -> Unit = {},
    isCollapsed: Boolean,
    highlightQuery: String,
    fontSize: Float,
    lineSpacing: Float,
    textColor: Color,
    accentColor: Color,
    isBookmarked: Boolean,
    hapticsEnabled: Boolean = true,
    sectionUnitSa: String?,
    sectionUnitEn: String?,
    divisionUnitSa: String,
    divisionUnitEn: String,
    hasPrevAdhikarana: Boolean,
    hasNextAdhikarana: Boolean,
    hasPrevVerse: Boolean,
    hasNextVerse: Boolean,
    onJumpPrevAdhikarana: () -> Unit,
    onJumpNextAdhikarana: () -> Unit,
    onJumpPrevVerse: () -> Unit,
    onJumpNextVerse: () -> Unit,
    onToggleCollapse: () -> Unit,
    onCopy: (CopyMode) -> Unit,
    onSave: (CopyMode) -> Unit,
    onToggleBookmark: () -> Unit
) {
    val lang = LocalUiLanguage.current
    var showActions by remember { mutableStateOf(false) }
    val sheetColor = MaterialTheme.colorScheme.surface

    Column(modifier = Modifier.fillMaxWidth()) {
        // Adhikarana name with its own jump arrows, as on macOS and Windows.
        if (entry.adhikarana.isNotBlank()) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                verticalAlignment = Alignment.CenterVertically
            ) {
                Surface(
                    color = accentColor.copy(alpha = 0.10f),
                    shape = MaterialTheme.shapes.small,
                    modifier = Modifier
                        .weight(1f, fill = false)
                        .combinedClickable(
                            onClick = { onCopy(CopyMode.VISIBLE) },
                            onLongClick = { showActions = true }
                        )
                ) {
                    Text(
                        text = highlightQueryText(entry.adhikarana, highlightQuery),
                        style = MaterialTheme.typography.labelMedium,
                        color = accentColor,
                        fontWeight = FontWeight.Bold,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis,
                        modifier = Modifier.padding(horizontal = 10.dp, vertical = 5.dp)
                    )
                }
                if (hasPrevAdhikarana) {
                    JumpArrow(
                        up = true,
                        description = t(lang, "पूर्वाधिकरणम्", "Previous adhikarana"),
                        tint = accentColor,
                        hapticsEnabled = hapticsEnabled,
                        onClick = onJumpPrevAdhikarana
                    )
                }
                if (hasNextAdhikarana) {
                    JumpArrow(
                        up = false,
                        description = t(lang, "उत्तराधिकरणम्", "Next adhikarana"),
                        tint = accentColor,
                        hapticsEnabled = hapticsEnabled,
                        onClick = onJumpNextAdhikarana
                    )
                }
            }
            Spacer(Modifier.height(2.dp))
        }

        Row(
            modifier = Modifier.fillMaxWidth(),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Text(
                text = highlightQueryText(entry.heading, highlightQuery),
                style = MaterialTheme.typography.labelLarge,
                color = accentColor,
                fontWeight = FontWeight.Bold,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis,
                modifier = Modifier
                    .weight(1f, fill = false)
                    .combinedClickable(
                        onClick = { onCopy(CopyMode.VISIBLE) },
                        onLongClick = { showActions = true }
                    )
            )
            if (hasPrevVerse) {
                JumpArrow(
                    up = true,
                    description = t(lang, "पूर्वमन्त्रः", "Previous verse"),
                    tint = textColor.copy(alpha = 0.7f),
                    hapticsEnabled = hapticsEnabled,
                    onClick = onJumpPrevVerse
                )
            }
            if (hasNextVerse) {
                JumpArrow(
                    up = false,
                    description = t(lang, "उत्तरमन्त्रः", "Next verse"),
                    tint = textColor.copy(alpha = 0.7f),
                    hapticsEnabled = hapticsEnabled,
                    onClick = onJumpNextVerse
                )
            }
            // Copy the visible text with a tap, the whole range on a long press,
            // as the cosmic reader's own copy button does.
            Box(
                modifier = Modifier
                    .size(32.dp)
                    .clip(CircleShape)
                    .combinedClickable(
                        onClick = { onCopy(CopyMode.VISIBLE) },
                        onLongClick = { showActions = true }
                    ),
                contentAlignment = Alignment.Center
            ) {
                Icon(
                    imageVector = Icons.Default.ContentCopy,
                    contentDescription = t(
                        lang,
                        "प्रतिलिपिः (दीर्घस्पर्शेन मन्त्रः, टीका च)",
                        "Copy (long press for mantra and commentary)"
                    ),
                    tint = textColor.copy(alpha = 0.7f),
                    modifier = Modifier.size(18.dp)
                )
            }
            IconButton(
                onClick = onToggleBookmark,
                modifier = Modifier.size(GranthaSpacing.minTouch)
            ) {
                Icon(
                    imageVector = if (isBookmarked) Icons.Default.Bookmark else Icons.Default.BookmarkBorder,
                    contentDescription = if (isBookmarked) {
                        t(lang, "चिह्नं निष्कासयतु", "Remove bookmark")
                    } else {
                        t(lang, "चिह्नयतु", "Bookmark this verse")
                    },
                    tint = if (isBookmarked) accentColor else textColor.copy(alpha = 0.55f),
                    modifier = Modifier.size(20.dp)
                )
            }
            IconButton(
                onClick = onToggleCollapse,
                modifier = Modifier.size(GranthaSpacing.minTouch)
            ) {
                Icon(
                    imageVector = if (isCollapsed) Icons.Default.ExpandMore else Icons.Default.ExpandLess,
                    contentDescription = if (isCollapsed) {
                        t(lang, "व्याख्यां दर्शयतु", "Show commentary")
                    } else {
                        t(lang, "व्याख्यां लोपयतु", "Hide commentary")
                    },
                    tint = textColor.copy(alpha = 0.55f),
                    modifier = Modifier.size(20.dp)
                )
            }
        }

        // Opened from a search: the words that matched sit at the head of the
        // verse, marked as on paper, so they do not have to be hunted for.
        if (!foundSnippet.isNullOrBlank()) {
            Spacer(Modifier.height(10.dp))
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .background(accentColor.copy(alpha = 0.06f), RoundedCornerShape(8.dp))
                    .clickable { onJumpToHit() }
                    .padding(horizontal = 8.dp, vertical = 6.dp),
                verticalAlignment = Alignment.Top
            ) {
                Text(
                    text = t(lang, "अन्वेषितम्", "Found"),
                    style = MaterialTheme.typography.labelSmall.copy(fontSize = 10.sp),
                    color = accentColor,
                    modifier = Modifier
                        .background(accentColor.copy(alpha = 0.14f), RoundedCornerShape(5.dp))
                        .padding(horizontal = 5.dp, vertical = 1.dp)
                )
                if (!foundSnippetLayer.isNullOrBlank()) {
                    Spacer(Modifier.width(6.dp))
                    // Which text it was found in: a grantha with four tikas
                    // says which one, as the search row does.
                    Text(
                        text = foundSnippetLayer,
                        style = MaterialTheme.typography.labelSmall.copy(fontSize = 10.sp),
                        color = accentColor,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis,
                        modifier = Modifier
                            .background(accentColor.copy(alpha = 0.14f), RoundedCornerShape(5.dp))
                            .padding(horizontal = 5.dp, vertical = 1.dp)
                    )
                }
                Spacer(Modifier.width(8.dp))
                Text(
                    text = highlightQueryText(foundSnippet, highlightQuery),
                    style = scriptureTeekaStyle(fontSize - 2f, lineSpacing, scriptureFamily),
                    color = textColor,
                    maxLines = 4,
                    overflow = TextOverflow.Ellipsis
                )
            }
        }

        // The line the words of an opened search hit stand on: the block the
        // search found them in when it says which tika that was, otherwise the
        // first block of the verse that holds them and is on the page, so the
        // page moves on to that line instead of stopping at the verse's top.
        val anchorText: String? = hitAnchor?.query?.let { q ->
            val layerText = hitAnchor.layerId
                .takeIf { it.isNotBlank() }
                ?.let { id ->
                    teekaOptions.firstOrNull { it.id == id }?.let { opt ->
                        entry.teekas[opt.id] ?: if (opt.id == teekaOptions.first().id) entry.teeka else null
                    }
                }
            when {
                layerText != null && layerText.contains(q, ignoreCase = true) -> layerText
                showMoola && entry.moola.contains(q, ignoreCase = true) -> entry.moola
                showBhashya && entry.bhashya.contains(q, ignoreCase = true) -> entry.bhashya
                isCollapsed -> null
                else -> teekaOptions
                    .filter { it.id in enabledTeekas }
                    .mapNotNull { opt ->
                        entry.teekas[opt.id]
                            ?: if (opt.id == teekaOptions.first().id) entry.teeka else null
                    }
                    .firstOrNull { it.contains(q, ignoreCase = true) }
            }
        }

        if (showMoola && entry.moola.isNotBlank()) {
            Spacer(Modifier.height(10.dp))
            ScriptureText(
                text = highlightQueryText(singleLines(entry.moola), highlightQuery),
                style = scriptureMoolaStyle(fontSize, lineSpacing, scriptureFamily),
                color = textColor,
                anchor = if (anchorText != null && anchorText == entry.moola) hitAnchor else null,
                modifier = Modifier
                    .fillMaxWidth()
                    .padding(horizontal = 2.dp)
                    // A long press anywhere on the mantra opens its actions;
                    // a tap still reaches the page's tap zones.
                    .pointerInput(Unit) {
                        detectTapGestures(onLongPress = { showActions = true })
                    }
            )
            Spacer(Modifier.height(8.dp))
            HorizontalDivider(color = accentColor.copy(alpha = 0.22f))
        }

        if (!isCollapsed) {
            val activeTeekaItems = teekaOptions.mapNotNull { opt ->
                if (opt.id in enabledTeekas) {
                    val teekaText = entry.teekas[opt.id]
                        ?: if (opt.id == teekaOptions.first().id) entry.teeka else ""
                    if (teekaText.isNotBlank()) opt to teekaText else null
                } else {
                    null
                }
            }
            val hasBhashyaBlock = showBhashya && entry.bhashya.isNotBlank()

            @Composable
            fun ProseBlock(modifier: Modifier = Modifier) {
                Column(
                    modifier = modifier
                        .background(accentColor.copy(alpha = 0.05f), shape = MaterialTheme.shapes.small)
                        .padding(horizontal = 12.dp, vertical = 10.dp)
                ) {
                    Text(
                        text = "॥ $proseLabelSa ॥",
                        style = MaterialTheme.typography.labelMedium,
                        color = accentColor,
                        fontWeight = FontWeight.Bold
                    )
                    Spacer(Modifier.height(4.dp))
                    ScriptureText(
                        text = highlightQueryText(
                            singleLines(entry.bhashya),
                            highlightQuery,
                            boldQuotes = true
                        ),
                        style = scriptureProseStyle(fontSize, lineSpacing, family = scriptureFamily),
                        color = textColor,
                        anchor = if (anchorText != null && anchorText == entry.bhashya) hitAnchor else null
                    )
                }
            }

            @Composable
            fun TeekaBlocks(modifier: Modifier = Modifier) {
                Column(modifier = modifier, verticalArrangement = Arrangement.spacedBy(10.dp)) {
                    activeTeekaItems.forEach { (opt, teekaText) ->
                        Row(
                            modifier = Modifier
                                .fillMaxWidth()
                                .height(IntrinsicSize.Min)
                                .padding(start = 2.dp, end = 4.dp)
                        ) {
                            Box(
                                modifier = Modifier
                                    .width(2.dp)
                                    .fillMaxHeight()
                                    .clip(RoundedCornerShape(2.dp))
                                    .background(accentColor.copy(alpha = 0.45f))
                            )
                            Spacer(Modifier.width(10.dp))
                            Column(modifier = Modifier.weight(1f)) {
                                Text(
                                    text = "॥ ${opt.nameSa} ॥",
                                    style = MaterialTheme.typography.labelMedium,
                                    color = accentColor,
                                    fontWeight = FontWeight.Bold
                                )
                                Spacer(Modifier.height(4.dp))
                                ScriptureText(
                                    text = highlightQueryText(
                                        singleLines(teekaText),
                                        highlightQuery,
                                        boldQuotes = true
                                    ),
                                    style = scriptureTeekaStyle(fontSize, lineSpacing, scriptureFamily),
                                    color = textColor.copy(alpha = 0.9f),
                                    anchor = if (anchorText != null && anchorText == teekaText) hitAnchor else null
                                )
                            }
                        }
                    }
                }
            }

            if (sideBySide && hasBhashyaBlock && activeTeekaItems.isNotEmpty()) {
                Spacer(Modifier.height(12.dp))
                // Half and half to begin with, and the rule between the two
                // columns is the handle: drag it and every verse follows,
                // double-tap it and the halves are equal again. It is drawn in
                // the page's own ink, never in the accent, and only thickens
                // while a finger is actually on it.
                val fraction = splitFraction.coerceIn(MIN_SPLIT, MAX_SPLIT)
                val liveFraction by rememberUpdatedState(fraction)
                var dragging by remember { mutableStateOf(false) }
                var lastTapUp by remember { mutableLongStateOf(0L) }
                val gripWidth by animateFloatAsState(
                    targetValue = if (dragging) 3f else 1f,
                    label = "splitGripWidth"
                )
                val gripAlpha by animateFloatAsState(
                    targetValue = if (dragging) 0.42f else 0.16f,
                    label = "splitGripAlpha"
                )
                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .drawBehind {
                            val x = size.width * fraction
                            val bar = gripWidth.dp.toPx()
                            val tall = if (dragging) 56.dp.toPx() else size.height
                            drawRoundRect(
                                color = textColor.copy(alpha = gripAlpha),
                                topLeft = Offset(x - bar / 2f, (size.height - tall) / 2f),
                                size = Size(bar, tall),
                                cornerRadius = CornerRadius(bar, bar)
                            )
                        }
                        .pointerInput(Unit) {
                            awaitEachGesture {
                                val down = awaitFirstDown(requireUnconsumed = false)
                                val width = size.width.toFloat().coerceAtLeast(1f)
                                val start = liveFraction
                                // Only a touch on the rule itself takes it, so
                                // a drag over the text still reads the page.
                                if (abs(down.position.x - width * start) >
                                    SPLIT_GRIP_ZONE.toPx()
                                ) {
                                    return@awaitEachGesture
                                }
                                down.consume()
                                var travelled = 0f
                                var tapped = true
                                while (true) {
                                    val event = awaitPointerEvent()
                                    val change = event.changes
                                        .firstOrNull { it.id == down.id }
                                        ?: return@awaitEachGesture
                                    if (change.pressed) {
                                        travelled += change.positionChange().x
                                        if (abs(travelled) > viewConfiguration.touchSlop) {
                                            tapped = false
                                            dragging = true
                                            onSplitFractionChanged(
                                                (start + travelled / width)
                                                    .coerceIn(MIN_SPLIT, MAX_SPLIT)
                                            )
                                        }
                                        change.consume()
                                    } else {
                                        dragging = false
                                        change.consume()
                                        if (tapped) {
                                            if (change.uptimeMillis - lastTapUp < 320L) {
                                                onSplitFractionChanged(0.5f)
                                                lastTapUp = 0L
                                            } else {
                                                lastTapUp = change.uptimeMillis
                                            }
                                        }
                                        return@awaitEachGesture
                                    }
                                }
                            }
                        },
                    verticalAlignment = Alignment.Top
                ) {
                    ProseBlock(modifier = Modifier.weight(fraction))
                    Spacer(Modifier.width(COLUMN_GAP))
                    TeekaBlocks(modifier = Modifier.weight(1f - fraction))
                }
            } else {
                if (hasBhashyaBlock) {
                    Spacer(Modifier.height(12.dp))
                    ProseBlock(modifier = Modifier.fillMaxWidth())
                }
                if (activeTeekaItems.isNotEmpty()) {
                    Spacer(Modifier.height(10.dp))
                    TeekaBlocks(modifier = Modifier.fillMaxWidth())
                }
            }
        }

        Spacer(Modifier.height(18.dp))
        HorizontalDivider(color = textColor.copy(alpha = 0.10f))
        Spacer(Modifier.height(18.dp))
    }

    if (showActions) {
        VerseActionsSheet(
            lang = lang,
            title = listOf(entry.adhikarana, entry.heading)
                .filter { it.isNotBlank() }
                .joinToString(" · "),
            sectionUnitSa = sectionUnitSa,
            sectionUnitEn = sectionUnitEn,
            divisionUnitSa = divisionUnitSa,
            divisionUnitEn = divisionUnitEn,
            isCollapsed = isCollapsed,
            isBookmarked = isBookmarked,
            sheetColor = sheetColor,
            textColor = textColor,
            accentColor = accentColor,
            onCopy = onCopy,
            onSave = onSave,
            onToggleCollapse = onToggleCollapse,
            onToggleBookmark = onToggleBookmark,
            onDismiss = { showActions = false }
        )
    }
}

/** Copy and save scopes for one verse, plus bookmark and collapse. */
@OptIn(ExperimentalMaterial3Api::class)
@Composable
private fun VerseActionsSheet(
    lang: UiLanguage,
    title: String,
    sectionUnitSa: String?,
    sectionUnitEn: String?,
    divisionUnitSa: String,
    divisionUnitEn: String,
    isCollapsed: Boolean,
    isBookmarked: Boolean,
    sheetColor: Color,
    textColor: Color,
    accentColor: Color,
    onCopy: (CopyMode) -> Unit,
    onSave: (CopyMode) -> Unit,
    onToggleCollapse: () -> Unit,
    onToggleBookmark: () -> Unit,
    onDismiss: () -> Unit
) {
    // Half expanded left a dim band across the page, so it opens whole.
    ModalBottomSheet(
        onDismissRequest = onDismiss,
        containerColor = sheetColor,
        contentColor = textColor,
        sheetState = rememberModalBottomSheetState(skipPartiallyExpanded = true),
        // No scrim: it turned the sepia app bar behind the sheet grey.
        scrimColor = Color.Transparent
    ) {
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .verticalScroll(rememberScrollState())
                .padding(horizontal = 20.dp)
                .padding(bottom = 28.dp)
        ) {
            Text(
                text = title,
                style = MaterialTheme.typography.titleMedium,
                fontWeight = FontWeight.Bold,
                color = accentColor,
                maxLines = 2,
                overflow = TextOverflow.Ellipsis
            )
            Spacer(Modifier.height(2.dp))
            Text(
                text = t(
                    lang,
                    "पाठं स्पृश्य प्रतिलिपिं कुरुत, चित्रं स्पृश्य फ़ाइलं रक्षतु।",
                    "Tap a scope to copy it, or its icon to save it as a .txt file."
                ),
                style = MaterialTheme.typography.bodySmall.copy(fontSize = 13.sp),
                color = textColor.copy(alpha = 0.7f)
            )
            Spacer(Modifier.height(10.dp))

            VerseActionRow(
                label = t(lang, "दृश्यः पाठः", "Visible text"),
                textColor = textColor,
                onCopy = { onDismiss(); onCopy(CopyMode.VISIBLE) },
                onSave = { onDismiss(); onSave(CopyMode.VISIBLE) }
            )
            VerseActionRow(
                label = t(lang, "पूर्णः मन्त्रः", "Whole mantra"),
                textColor = textColor,
                onCopy = { onDismiss(); onCopy(CopyMode.MANTRA) },
                onSave = { onDismiss(); onSave(CopyMode.MANTRA) }
            )
            VerseActionRow(
                label = t(lang, "मन्त्रः + टीका", "Mantra + commentary"),
                textColor = textColor,
                onCopy = { onDismiss(); onCopy(CopyMode.MANTRA_WITH_TEEKA) },
                onSave = { onDismiss(); onSave(CopyMode.MANTRA_WITH_TEEKA) }
            )
            if (sectionUnitSa != null && sectionUnitEn != null) {
                VerseActionRow(
                    label = t(lang, wholeSa(sectionUnitSa), "Whole $sectionUnitEn"),
                    textColor = textColor,
                    onCopy = { onDismiss(); onCopy(CopyMode.SECTION) },
                    onSave = { onDismiss(); onSave(CopyMode.SECTION) }
                )
            }
            VerseActionRow(
                label = t(lang, wholeSa(divisionUnitSa), "Whole $divisionUnitEn"),
                textColor = textColor,
                onCopy = { onDismiss(); onCopy(CopyMode.DIVISION) },
                onSave = { onDismiss(); onSave(CopyMode.DIVISION) }
            )

            HorizontalDivider(Modifier.padding(vertical = 10.dp))

            TextButton(
                onClick = { onDismiss(); onToggleBookmark() },
                modifier = Modifier.fillMaxWidth()
            ) {
                Text(
                    text = if (isBookmarked) {
                        t(lang, "चिह्नं निष्कासयतु", "Remove bookmark")
                    } else {
                        t(lang, "चिह्नयतु", "Bookmark this verse")
                    },
                    color = accentColor,
                    fontWeight = FontWeight.Bold
                )
            }
            TextButton(
                onClick = { onDismiss(); onToggleCollapse() },
                modifier = Modifier.fillMaxWidth()
            ) {
                Text(
                    text = if (isCollapsed) {
                        t(lang, "व्याख्यां दर्शयतु", "Show commentary")
                    } else {
                        t(lang, "व्याख्यां लोपयतु", "Hide commentary")
                    },
                    color = accentColor,
                    fontWeight = FontWeight.Bold
                )
            }
        }
    }
}

/** One copy scope: the label copies, the trailing icon saves as .txt. */
@Composable
private fun VerseActionRow(
    label: String,
    textColor: Color,
    onCopy: () -> Unit,
    onSave: () -> Unit
) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .heightIn(min = GranthaSpacing.minTouch),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Text(
            text = label,
            style = MaterialTheme.typography.bodyLarge,
            color = textColor,
            modifier = Modifier
                .weight(1f)
                .clip(MaterialTheme.shapes.small)
                .clickable(onClick = onCopy)
                .padding(vertical = 10.dp, horizontal = 4.dp),
            maxLines = 2,
            overflow = TextOverflow.Ellipsis
        )
        IconButton(
            onClick = onSave,
            modifier = Modifier.size(GranthaSpacing.minTouch)
        ) {
            Icon(
                imageVector = Icons.Default.Save,
                contentDescription = t(LocalUiLanguage.current, "फ़ाइल रूपेण रक्षतु", "Save as a text file"),
                tint = textColor.copy(alpha = 0.6f),
                modifier = Modifier.size(18.dp)
            )
        }
    }
}


/**
 * The small arrow beside a mantra: it steps to the neighbouring verse or
 * adhikarana without leaving the page. Kept under the touch minimum on
 * purpose, like the macOS and Windows reader, so the row stays one line.
 */
@Composable
private fun JumpArrow(
    up: Boolean,
    description: String,
    tint: Color,
    hapticsEnabled: Boolean = true,
    onClick: () -> Unit
) {
    val haptic = LocalHapticFeedback.current
    IconButton(
        onClick = {
            if (hapticsEnabled) haptic.performHapticFeedback(HapticFeedbackType.TextHandleMove)
            onClick()
        },
        modifier = Modifier.size(32.dp)
    ) {
        Icon(
            imageVector = if (up) Icons.Default.ArrowUpward else Icons.Default.ArrowDownward,
            contentDescription = description,
            tint = tint,
            modifier = Modifier.size(18.dp)
        )
    }
}
