package com.advaitagranthaah.reader.ui

import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.AnnotatedString
import androidx.compose.ui.text.SpanStyle
import androidx.compose.ui.text.buildAnnotatedString
import androidx.compose.ui.text.font.FontWeight
import com.advaitagranthaah.reader.model.VerseEntry

/**
 * The text as a search sees it. The corpus keeps the traditional space before
 * a daṇḍa as a non-breaking space so a line cannot begin with one; for matching
 * and highlighting that is just a space, and both sides are normalised so the
 * offsets stay where they were (one character for one).
 */
internal fun searchable(text: String): String = text.replace('\u00A0', ' ')

/**
 * Where a line may break inside a long compound.
 *
 * A Sanskrit compound can be wider than a whole line, and the line breaker then
 * moves it down whole, stranding the short word before it — `विद्या` ends the
 * line, `न` sits alone on the next one, and the rest of the line is empty.
 * Between two clusters goes a zero-width space, which the breaker will always
 * use. It is invisible and never reaches the corpus: this is the drawn string,
 * not the data.
 *
 * The hyphen a break earns is drawn by the page ([ScriptureText] in VerseBlock),
 * not by the platform: Android does not print a soft hyphen at every break, and
 * where it did it printed one too low on some device fonts, which read as an
 * underscore. One drawn stroke, at the line's own baseline, keeps it a hyphen.
 *
 * Only words longer than the narrowest line get the marks, so ordinary words are
 * never cut, and a break keeps at least two clusters on each side of the drawn
 * hyphen: a lone akshara before or after it (`वेदः प्र- / त्यक्ष…`,
 * `दर्शना- / त्`) is what readers objected to (2026-12-14). Search and
 * highlight are worked out on the plain text and their offsets carried across,
 * so a query that sits inside a long compound still lights up.
 */
private const val BREAKABLE_FROM = 24
private const val BREAK_MARKS = "\u200B"

/**
 * The quotation a bhāṣya or ṭīkā makes of the mantra, in bold as the printed
 * editions set it. One line here turns it off again.
 */
const val BOLD_MANTRA_QUOTES = true

/** A drawn string, with where every index of the plain text landed in it. */
private class Decorated(val text: String, val offsets: IntArray) {
    fun at(index: Int): Int = if (index in offsets.indices) offsets[index] else text.length
}

private fun decorateLongWords(text: String): Decorated {
    if (text.length < BREAKABLE_FROM) {
        return Decorated(text, IntArray(text.length + 1) { it })
    }
    val out = StringBuilder(text.length + text.length / 10)
    val offsets = IntArray(text.length + 1)
    var i = 0
    while (i < text.length) {
        if (text[i].isWhitespace()) {
            offsets[i] = out.length
            out.append(text[i])
            i++
            continue
        }
        var end = i
        while (end < text.length && !text[end].isWhitespace()) end++
        offsets[i] = out.length
        out.append(text[i])
        val marks = end - i >= BREAKABLE_FROM
        val breaks = if (marks) breakPositions(text, i, end) else emptySet()
        for (k in i + 1 until end) {
            if (k in breaks) out.append(BREAK_MARKS)
            offsets[k] = out.length
            out.append(text[k])
        }
        i = end
    }
    offsets[text.length] = out.length
    return Decorated(out.toString(), offsets)
}

/**
 * The places in one word where a line may end, with at least two clusters left
 * on each side of the drawn hyphen. A break that leaves a single akshara on one
 * side (`प्र-`, `-त्`) reads as a stray mark rather than a split compound, so
 * those positions are simply not offered and the breaker picks an earlier or
 * later one.
 */
private fun breakPositions(text: String, start: Int, end: Int): Set<Int> {
    val starts = ArrayList<Int>()
    starts.add(start)
    for (k in start + 1 until end) {
        if (canBreakBefore(text, k)) starts.add(k)
    }
    if (starts.size < 4) return emptySet()
    return (2..starts.size - 2).mapTo(HashSet()) { starts[it] }
}

/** A consonant that does not hang off the one before it starts a new cluster. */
private fun canBreakBefore(text: String, index: Int): Boolean {
    val c = text[index]
    if (c < '\u0915' || c > '\u0939' || c == '\u093D') return false
    return when (text[index - 1]) {
        '\u094D', '\u200C', '\u200D' -> false
        else -> true
    }
}

fun highlightQueryText(
    text: String,
    query: String,
    // Bright yellow on dark ink: the one mark that reads in all four
    // modes and cannot be mistaken for the page's accent.
    highlightBg: Color = Color(0xFFFFEB3B),
    highlightFg: Color = Color(0xFF1A120B),
    // Bhāṣya and ṭīkā only: the mantra they quote is set in bold.
    boldQuotes: Boolean = false
): AnnotatedString {
    val q = searchable(query.trim())
    val hay = searchable(text)
    val hits = ArrayList<Int>()
    if (q.isNotEmpty() && q.length <= hay.length) {
        var at = 0
        while (at < hay.length) {
            val index = hay.indexOf(q, at, ignoreCase = true)
            if (index < 0) break
            hits.add(index)
            at = index + q.length
        }
    }
    val quoted = if (boldQuotes && BOLD_MANTRA_QUOTES) quoteSpans(text) else emptyList()
    // Always drawn through the decoration, even with no query and no quotation,
    // so a paragraph whose compound is wider than the line still gets its marks.
    val body = decorateLongWords(text)
    return buildAnnotatedString {
        append(body.text)
        for ((start, end) in quoted) {
            addStyle(SpanStyle(fontWeight = FontWeight.Bold), body.at(start), body.at(end))
        }
        for (start in hits) {
            addStyle(
                style = SpanStyle(
                    background = highlightBg,
                    color = highlightFg,
                    fontWeight = FontWeight.Bold
                ),
                start = body.at(start),
                end = body.at(start + q.length)
            )
        }
    }
}

/** The ṭīkā a query sits in, so opening a hit can show that ṭīkā. */
fun matchTeekaId(entry: VerseEntry, rawQuery: String): String? {
    val q = searchable(rawQuery.trim())
    if (q.isEmpty()) return null
    return entry.teekas.entries.firstOrNull { (_, text) ->
        searchable(text).contains(q, ignoreCase = true)
    }?.key
}

/**
 * The text a bhāṣya or ṭīkā quotes with ‘…’ — the mantra or sūtra words, which
 * the printed editions set in bold.
 *
 * A paragraph whose marks do not pair up is left plain: a stray ’ would
 * otherwise set the whole rest of the paragraph in bold, and there are entries
 * that carry one.
 */
private fun quoteSpans(text: String): List<Pair<Int, Int>> {
    if (text.count { it == '\u2018' } != text.count { it == '\u2019' }) return emptyList()
    val spans = ArrayList<Pair<Int, Int>>()
    var open = -1
    for (i in text.indices) {
        when (text[i]) {
            '\u2018' -> if (open < 0) open = i
            '\u2019' -> if (open >= 0) {
                if (i > open + 1) spans.add((open + 1) to i)
                open = -1
            }
        }
    }
    return spans
}

fun extractMatchSnippet(entry: VerseEntry, rawQuery: String, radius: Int = 70): String {
    val q = searchable(rawQuery.trim())
    val candidates = buildList {
        add(entry.moola)
        add(entry.bhashya)
        add(entry.teeka)
        addAll(entry.teekas.values)
    }
    if (q.isNotEmpty()) {
        for (field in candidates) {
            val idx = searchable(field).indexOf(q, ignoreCase = true)
            if (idx >= 0) {
                val start = maxOf(0, idx - radius)
                val end = minOf(field.length, idx + q.length + radius)
                val prefix = if (start > 0) "…" else ""
                val suffix = if (end < field.length) "…" else ""
                return prefix + field.substring(start, end).replace('\n', ' ') + suffix
            }
        }
    }
    return entry.moola.ifBlank { entry.bhashya }.take(140).replace('\n', ' ')
}

/**
 * Which layer of a verse a query matched, as the pair the caller shows: a hit
 * that matched a teeka reads differently from one that matched the moola, and
 * the reader should know before opening the book.
 */
fun matchLayer(entry: VerseEntry, rawQuery: String): Pair<String, String>? {
    val q = searchable(rawQuery.trim())
    if (q.isEmpty()) return null
    fun has(text: String) = searchable(text).contains(q, ignoreCase = true)
    return when {
        has(entry.moola) -> "मूलम्" to "moola"
        has(entry.bhashya) -> "भाष्यम्" to "bhashya"
        entry.teekas.values.any { has(it) } || has(entry.teeka) -> "टीका" to "teeka"
        has(entry.heading) -> "शीर्षकम्" to "heading"
        has(entry.adhikarana) -> "अधिकरणम्" to "adhikarana"
        else -> null
    }
}


/** One place a query occurs: which layer it sits in, and the words around it. */
data class VerseMatch(
    val layerSa: String,
    val layerEn: String,
    val snippet: String,
    /** The ṭīkā the match sits in, so opening it can switch that ṭīkā on. */
    val layerId: String = ""
)

/**
 * Every place a query occurs in one verse, one entry per occurrence, in the order
 * the layers are read. A word that sits three times in a ṭīkā answers with three
 * lines, not with one line for the verse.
 */
fun verseMatches(
    entry: VerseEntry,
    rawQuery: String,
    proseLabelSa: String,
    teekaNames: Map<String, String>,
    radius: Int = 60
): List<VerseMatch> {
    val q = searchable(rawQuery.trim())
    if (q.isEmpty()) return emptyList()
    val out = ArrayList<VerseMatch>()

    fun scan(labelSa: String, labelEn: String, text: String, layerId: String = "") {
        if (text.isBlank()) return
        val hay = searchable(text)
        var at = 0
        while (true) {
            val index = hay.indexOf(q, at, ignoreCase = true)
            if (index < 0) return
            val start = maxOf(0, index - radius)
            val end = minOf(text.length, index + q.length + radius)
            val prefix = if (start > 0) "…" else ""
            val suffix = if (end < text.length) "…" else ""
            val body = text.substring(start, end).replace('\n', ' ').trim()
            out.add(VerseMatch(labelSa, labelEn, prefix + body + suffix, layerId))
            at = index + q.length
        }
    }

    scan("मूलम्", "Moola", entry.moola)
    scan(proseLabelSa, "Bhashya", entry.bhashya)
    if (entry.teekas.isEmpty()) {
        scan("टीका", "Teeka", entry.teeka)
    } else {
        for ((id, text) in entry.teekas) {
            scan(teekaNames[id] ?: "टीका", "Teeka", text, id)
        }
    }
    return out
}

/**
 * How many places in a verse hold the query, counted the way the reader lists
 * them and the way macOS counts them: every occurrence, in code units, in the
 * moola, the bhashya and each tika.
 *
 * A heading or an adhikarana alone names no line to read, so a verse that only
 * matched there carries no place and is not counted, as on macOS.
 */
fun countMatches(entry: VerseEntry, rawQuery: String): Int {
    val q = searchable(rawQuery.trim())
    if (q.isEmpty()) return 0

    fun count(text: String): Int {
        if (text.isBlank()) return 0
        val hay = searchable(text)
        var found = 0
        var at = 0
        while (true) {
            val index = hay.indexOf(q, at, ignoreCase = true)
            if (index < 0) return found
            found += 1
            at = index + q.length
        }
    }

    var total = count(entry.moola) + count(entry.bhashya)
    if (entry.teekas.isEmpty()) {
        total += count(entry.teeka)
    } else {
        for (text in entry.teekas.values) total += count(text)
    }
    return total
}
