package com.advaitagranthaah.reader.ui

/** The verse number a mūla ends with ("… ॥१२॥"), or null when it has none. */
private fun trailingVerseNumber(moola: String): String? {
    val found = Regex("[०-९]+\\s*॥\\s*$").find(moola.trim()) ?: return null
    return found.value.filter { it in '०'..'९' }.takeIf { it.isNotEmpty() }
}

/**
 * The text's own word for one verse: a sūtra in the Brahma Sūtras, a śloka in
 * the Gītā and the stotras, a mantra in the Upaniṣads and the prose works.
 */
fun verseUnitSa(bookId: String, collection: String): String = when {
    bookId == "brahmasutra" -> "सूत्रम्"
    bookId == "gita" || collection == "stotra" -> "श्लोकः"
    else -> "मन्त्रः"
}

/**
 * Where reading stopped, in the grantha's own units — the chapter's title, the
 * inner unit its heading names, and the verse with its number:
 * `तृतीयोऽध्यायः · तृतीयं ब्राह्मणम् · मन्त्रः १२`.
 *
 * Whichever part a text does not have is left out, so a prose work reads as its
 * chapter and section, and a verse without a number as its chapter and heading.
 */
fun positionLabelSa(chapterTitle: String, heading: String, moola: String, verseUnit: String): String =
    listOfNotNull(
        chapterTitle.takeIf { it.isNotBlank() },
        heading.takeIf { it.isNotBlank() },
        trailingVerseNumber(moola)?.let { "$verseUnit $it" }
    ).joinToString(" · ")
