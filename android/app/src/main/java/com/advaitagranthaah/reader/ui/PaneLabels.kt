package com.advaitagranthaah.reader.ui

/**
 * The contents pane's letters and numbers.
 *
 * Every level of the pane is a Devanagari letter for the grantha's own unit —
 * `अ` for an adhyāya, `ब्र.` for a brāhmaṇa, `पा` for a pāda, `ख` for a
 * khaṇḍa, `प्र` for a prakaraṇa — with the numbers it holds beside it. The
 * corpus names the unit itself (a section's own words, a verse's heading after
 * `•`), so the letters come from the text and are right for all forty
 * granthas, exactly as they are on the Mac.
 */
internal object PaneLabels {
    /** Every unit a chapter, a section or a verse is counted in. */
    private val units = listOf(
        "अध्याय" to "अ",
        "विभाग" to "वि",
        "ब्राह्मण" to "ब्र.",
        "नुवाक" to "अनु",
        "परिच्छेद" to "प",
        "प्रकरण" to "प्र",
        "मुण्डक" to "मु",
        "वर्णक" to "व",
        "वल्ली" to "व",
        "सूत्र" to "सू",
        "स्तोत्र" to "स्तो",
        "मन्त्र" to "मं.",
        "श्लोक" to "श्लो.",
        "कारिका" to "का.",
        "पाद" to "पा",
        "खण्ड" to "ख",
        "प्रश्न" to "प्र"
    )

    /** The ordinal a section's name opens with, and the number it stands for. */
    private val ordinals = listOf(
        "प्रथम" to "१", "द्वितीय" to "२", "तृतीय" to "३", "चतुर्थ" to "४",
        "पञ्चम" to "५", "षष्ठ" to "६", "सप्तम" to "७", "अष्टम" to "८",
        "नवम" to "९", "दशम" to "१०", "एकादश" to "११", "द्वादश" to "१२",
        "त्रयोदश" to "१३", "चतुर्दश" to "१४", "पञ्चदश" to "१५", "षोडश" to "१६",
        "सप्तदश" to "१७", "अष्टादश" to "१८", "एकोनविंश" to "१९", "विंश" to "२०"
    )

    /** The books whose sections are their topics and name no unit at all. */
    private val topicBooks = setOf("vivekachudamani", "advaitasiddhi", "siddhantalesha")

    private val devaDigits = '०'..'९'

    /** The letter a unit is written as, or its first letter when it is one the
     *  pane has never seen. */
    fun letter(of: String): String =
        units.firstOrNull { of.contains(it.first) }?.second
            ?: of.firstOrNull()?.toString().orEmpty()

    /** The unit a word *is* — "श्लोकः" → श्लोक, with the visarga it carries —
     *  or null when the word is some other (a topic's compound, say). */
    private fun labelUnit(of: String): String? = units.firstOrNull { unit ->
        (of.length == unit.first.length || of.length == unit.first.length + 1) &&
            of.startsWith(unit.first)
    }?.first

    /** The first unit named inside a text — "प्रथमः पादः" → पाद. */
    fun unitIn(text: String): String? = units.firstOrNull { text.contains(it.first) }?.first

    /** The number a verse's heading carries — the last one it holds, as the
     *  sūtras and mantras are labelled ("… • सूत्रम् १९" → १९, "… (२)" → २) —
     *  or null for a heading that carries none. */
    fun verseNumber(heading: String): String? {
        var number: String? = null
        var current = StringBuilder()
        for (ch in heading) {
            if (ch in devaDigits) {
                current.append(ch)
            } else if (current.isNotEmpty()) {
                number = current.toString()
                current = StringBuilder()
            }
        }
        if (current.isNotEmpty()) number = current.toString()
        return number
    }

    /** The number a section's name is known by — the ordinal it opens with
     *  ("प्रथमः पादः" → १) or the number it holds ("१. गुरुनमस्कारः" → १) — and
     *  null for a section that is only introduced ("प्रास्ताविकम्"). */
    fun sectionNumber(name: String): String? {
        ordinals.firstOrNull { name.startsWith(it.first) }?.let { return it.second }
        return name.firstOrNull { it in devaDigits }?.toString()
    }

    /** The sections' letter: the unit they name themselves by, or the grantha's
     *  own for the texts whose sections are their topics. */
    fun sectionLetter(names: List<String>, bookId: String): String? {
        if (bookId in topicBooks) return letter("प्रकरण")
        return names.firstNotNullOfOrNull { unitIn(it) }?.let { letter(it) }
    }

    /** The verses' letter: the unit a heading names after `•` or opens with; a
     *  heading that names none falls back to its section, then its chapter. */
    fun verseLetter(headings: List<String>, section: String?, chapter: String): String {
        headings.forEach { heading ->
            val parts = heading.split('•')
            if (parts.size > 1) {
                unitIn(parts[1])?.let { return letter(it) }
            }
        }
        headings.forEach { heading ->
            labelUnit(heading.substringBefore(' '))?.let { return letter(it) }
        }
        return section ?: chapter
    }

    /** The word the grantha calls one verse by — सूत्रम्, मन्त्रः, श्लोकः — from
     *  a heading that names it, or the grantha's own unit when none does. */
    fun verseWord(headings: List<String>, fallback: String): String {
        headings.forEach { heading ->
            val parts = heading.split('•')
            if (parts.size > 1) {
                unitIn(parts[1])?.let { unit ->
                    return parts[1].split(' ').firstOrNull { it.startsWith(unit) } ?: unit
                }
            }
        }
        headings.forEach { heading ->
            val first = heading.substringBefore(' ')
            labelUnit(first)?.let { return first }
        }
        return fallback
    }
}
