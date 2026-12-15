package com.advaitagranthaah.reader.ui

import androidx.compose.ui.graphics.Color

/**
 * A colour per collection, so the section headings can be told apart without
 * adding a mark to every row. There is deliberately no per-grantha glyph: a
 * badge repeating प्र beside each title told the reader nothing.
 */
data class GranthaIdentity(
    val accent: Color,
    val labelSa: String,
    val labelEn: String
)

private val Prasthana = GranthaIdentity(Color(0xFF8B4513), "प्रस्थानत्रयी", "Prasthanatrayi")
private val Prakarana = GranthaIdentity(Color(0xFF6D4C41), "प्रकरणग्रन्थाः", "Prakarana Granthas")
private val Stotra = GranthaIdentity(Color(0xFF9C6B1E), "स्तोत्राणि", "Stotras")
private val Shishya = GranthaIdentity(Color(0xFF5D4037), "इतरे ग्रन्थाः", "Other Granthas")
private val Unknown = GranthaIdentity(Color(0xFF7B3F00), "ग्रन्थाः", "Texts")

fun identityFor(collection: String): GranthaIdentity = when (collection) {
    "prasthana" -> Prasthana
    "prakarana" -> Prakarana
    "stotra" -> Stotra
    "shishya" -> Shishya
    else -> Unknown
}

/** Section label for a catalogue category, used as a list heading. */
fun categoryLabelSa(category: String): String = when (category) {
    "upanishad" -> "उपनिषदः"
    "brahmasutra" -> "ब्रह्मसूत्राणि"
    "gita" -> "भगवद्गीता"
    "shankara" -> "आचार्यशङ्करः"
    "post" -> "इतरे आचार्याः"
    "stotra" -> "स्तोत्राणि"
    "shishya" -> "इतरे ग्रन्थाः"
    else -> "अन्ये"
}

fun categoryLabelEn(category: String): String = when (category) {
    "upanishad" -> "Upanishads"
    "brahmasutra" -> "Brahma Sutras"
    "gita" -> "Bhagavad Gita"
    "shankara" -> "Adi Shankara"
    "post" -> "Other authors"
    "stotra" -> "Stotras"
    "shishya" -> "Other granthas"
    else -> "Other"
}
