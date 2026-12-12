package com.advaitagranthaah.reader.ui

/** How each unit is cut to a token of the place line. */
private val UNIT_TOKEN = mapOf(
    "अध्यायः" to "अ.", "ब्राह्मणम्" to "ब्रा.", "खण्डः" to "ख.", "कण्डः" to "क.",
    "पादः" to "प.", "मन्त्रः" to "मं.", "सूत्रम्" to "सू.", "श्लोकः" to "श्लो.",
    "अनुवाकः" to "अनु.", "विभागः" to "वि.", "वर्णकम्" to "व.", "वल्ली" to "व.",
    "प्रकरणम्" to "प्र.", "परिच्छेदः" to "परि.", "उपनिषद्" to "उ."
)

/** The ordinal a heading starts with, and the digit it becomes. */
private val ORDINAL = listOf(
    "प्रथम" to "१", "द्वितीय" to "२", "तृतीय" to "३", "चतुर्थ" to "४", "पञ्चम" to "५",
    "षष्ठ" to "६", "सप्तम" to "७", "अष्टम" to "८", "नवम" to "९", "दशम" to "१०",
    "एकादश" to "११", "द्वादश" to "१२", "त्रयोदश" to "१३", "चतुर्दश" to "१४",
    "पञ्चदश" to "१५", "षोडश" to "१६"
)

private fun deva(value: String): String =
    value.map { if (it in '0'..'9') "०१२३४५६७८९"[it - '0'] else it }.joinToString("")

/** One token: "४ अ." → "अ.४", "मन्त्रः १५" → "मं.१५". */
private fun token(unit: String, number: String): String = "${unit}$number"

/**
 * Where reading stopped, as short as it can be said:
 * `अ.४ ब्रा. ३ मं. १५` — each unit an abbreviation with its own number.
 *
 * The heading already names the inner unit and the verse ("प्रथमं ब्राह्मणम् •
 * मन्त्रः २"), so the verse is never repeated; a heading with no verse simply
 * reads shorter, and whichever part a text does not have is left out.
 */
fun positionLabelSa(chapterNumber: Int, chapterUnit: String, heading: String): String {
    val parts = mutableListOf(token(UNIT_TOKEN[chapterUnit] ?: chapterUnit, deva(chapterNumber.toString())))
    for (part in heading.split("•")) {
        val words = part.trim().split(" ").filter { it.isNotEmpty() }
        if (words.isEmpty()) continue
        // The unit can sit anywhere in the part ("मन्त्रः १५"), and the number
        // is either the ordinal it opens with or the digit it carries.
        val number = (ORDINAL.firstOrNull { words[0].startsWith(it.first) }?.second
            ?: words.firstOrNull { w -> w.any { it in '०'..'९' } })
            ?.filter { it in '०'..'९' }
        val unit = words.firstNotNullOfOrNull { UNIT_TOKEN[it] }
        when {
            unit != null && number != null -> parts.add(token(unit, deva(number)))
            unit != null -> parts.add(token(unit, ""))
            number != null -> parts.add(deva(number))
            else -> parts.add(part.trim())
        }
    }
    return parts.joinToString(" ")
}
