package com.advaitagranthaah.reader.ui

/** The unit words as they stand in a heading, and how they are shortened. */
private val UNIT_ABBREV = mapOf(
    "ब्राह्मणम्" to "ब्र.", "खण्डः" to "ख.", "कण्डः" to "क.", "पादः" to "प.",
    "मन्त्रः" to "मं.", "सूत्रम्" to "सू.", "श्लोकः" to "श्लो.", "अनुवाकः" to "अनु.",
    "विभागः" to "वि.", "वर्णकम्" to "व.", "वल्ली" to "व.", "प्रकरणम्" to "प्र.",
    "परिच्छेदः" to "परि."
)

/** The ordinal a heading starts with, and the digit it becomes. */
private val ORDINAL = listOf(
    "प्रथम" to "१", "द्वितीय" to "२", "तृतीय" to "३", "चतुर्थ" to "४", "पञ्चम" to "५",
    "षष्ठ" to "६", "सप्तम" to "७", "अष्टम" to "८", "नवम" to "९", "दशम" to "१०",
    "एकादश" to "११", "द्वादश" to "१२", "त्रयोदश" to "१३", "चतुर्दश" to "१४",
    "पञ्चदश" to "१५", "षोडश" to "१६"
)

private fun deva(value: Int): String =
    value.toString().map { if (it in '0'..'9') "०१२३४५६७८९"[it - '0'] else it }.joinToString("")

/** One part of a heading, shortened: "प्रथमं ब्राह्मणम्" → "१ ब्र.". */
private fun shorten(part: String): String {
    val words = part.trim().split(" ").filter { it.isNotEmpty() }.toMutableList()
    if (words.isEmpty()) return part.trim()
    ORDINAL.firstOrNull { words[0].startsWith(it.first) }?.let { words[0] = it.second }
    UNIT_ABBREV[words.last()]?.let { words[words.lastIndex] = it }
    return words.joinToString(" ")
}

/**
 * Where reading stopped, short enough for the library's own line:
 * `१ अ. · १ ब्र. · २ मं.` — the chapter with its unit, then the heading's
 * own parts with their ordinals and units shortened.
 *
 * The heading already names the inner unit and the verse ("प्रथमं ब्राह्मणम् •
 * मन्त्रः २"), so the number is never added twice; a heading that carries no
 * verse simply reads shorter. Whichever part a text has nothing for is left out.
 */
fun positionLabelSa(chapterNumber: Int, chapterUnit: String, heading: String): String {
    val parts = mutableListOf("${deva(chapterNumber)} ${UNIT_ABBREV[chapterUnit] ?: chapterUnit}")
    for (part in heading.split("•")) {
        val trimmed = part.trim()
        if (trimmed.isNotEmpty()) parts.add(shorten(trimmed))
    }
    return parts.joinToString(" · ")
}
