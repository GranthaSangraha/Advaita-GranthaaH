import Foundation

/// The contents pane's letters and numbers.
///
/// Every level of the pane is a Devanagari letter for the grantha's own unit —
/// `अ` for an adhyāya, `ब्र.` for a brāhmaṇa, `पा` for a pāda, `ख` for a
/// khaṇḍa, `प्र` for a prakaraṇa — with the numbers it holds beside it. The
/// corpus names the unit itself: a chapter by its division term
/// (`SanskritFormat.divisionTerms`), a section by its own words ("प्रथमः पादः",
/// "द्वितीयं ब्राह्मणम्"), a verse by the part of its heading after `•`
/// ("… • सूत्रम् १२") — so the letters come from the text and are right for
/// all forty granthas, not from a list of them.
enum PaneLabels {
    /// Every unit a chapter, a section or a verse is counted in, and the
    /// letter it is written as. `nuvāka` has lost its first vowel to a
    /// sandhi in the text ("प्रथमोऽनुवाकः"), so it is named by the part that
    /// survives.
    private static let units: [(word: String, letter: String)] = [
        ("अध्याय", "अ"),
        ("विभाग", "वि"),
        ("ब्राह्मण", "ब्र."),
        ("नुवाक", "अनु"),
        ("परिच्छेद", "प"),
        ("प्रकरण", "प्र"),
        ("मुण्डक", "मु"),
        ("वर्णक", "व"),
        ("वल्ली", "व"),
        ("सूत्र", "सू"),
        ("स्तोत्र", "स्तो"),
        ("मन्त्र", "मं."),
        ("श्लोक", "श्लो."),
        ("कारिका", "का."),
        ("पाद", "पा"),
        ("खण्ड", "ख"),
        ("प्रश्न", "प्र"),
    ]

    /// The ordinal a section's name opens with, and the number it stands for.
    private static let ordinals: [(word: String, number: String)] = [
        ("प्रथम", "१"), ("द्वितीय", "२"), ("तृतीय", "३"), ("चतुर्थ", "४"),
        ("पञ्चम", "५"), ("षष्ठ", "६"), ("सप्तम", "७"), ("अष्टम", "८"),
        ("नवम", "९"), ("दशम", "१०"), ("एकादश", "११"), ("द्वादश", "१२"),
        ("त्रयोदश", "१३"), ("चतुर्दश", "१४"), ("पञ्चदश", "१५"), ("षोडश", "१६"),
        ("सप्तदश", "१७"), ("अष्टादश", "१८"), ("एकोनविंश", "१९"), ("विंश", "२०"),
        ("एकविंश", "२१"), ("द्वाविंश", "२२"), ("त्रयोविंश", "२३"), ("चतुर्विंश", "२४"),
        ("पञ्चविंश", "२५"), ("षड्विंश", "२६"),
    ]

    private static let devaDigits: ClosedRange<Unicode.Scalar> = "०"..."९"

    /// Whether a word sits inside a text, compared scalar by scalar.
    ///
    /// Swift's own `contains` compares whole clusters, and a consonant with a
    /// visarga is one cluster: "प्रथमः पादः" would never be found to hold
    /// "पाद", because its last word is the cluster "दः". This is the same
    /// lesson the place's own line carries (`PositionLabel`'s ordinals are
    /// matched on scalars for the same reason).
    static func holds(_ word: String, in text: String) -> Bool {
        let hay = Array(text.unicodeScalars)
        let needle = Array(word.unicodeScalars)
        guard !needle.isEmpty, hay.count >= needle.count else { return false }
        for start in 0...(hay.count - needle.count)
        where hay[start..<(start + needle.count)].elementsEqual(needle) {
            return true
        }
        return false
    }

    /// The letter a unit is written as — `अ` for an adhyāya, `ब्र.` for a
    /// brāhmaṇa — or the unit's first letter when the pane has never seen it.
    static func letter(of unit: String) -> String {
        for known in units where holds(known.word, in: unit) { return known.letter }
        return unit.first.map(String.init) ?? ""
    }

    /// The unit a word *is* — "श्लोकः" → श्लोक, "मन्त्रः" → मन्त्र — with the
    /// visarga it carries in the text, or nil when the word is some other.
    private static func labelUnit(_ word: String) -> String? {
        let scalars = Array(word.unicodeScalars)
        for known in units {
            let body = Array(known.word.unicodeScalars)
            guard scalars.count == body.count || scalars.count == body.count + 1 else { continue }
            if scalars.starts(with: body) { return known.word }
        }
        return nil
    }

    /// The first unit named inside a text — "प्रथमः पादः" → पाद, "… • सूत्रम्
    /// १२" → सूत्र — or nil when the text names none.
    static func unit(in text: String) -> String? {
        for known in units where holds(known.word, in: text) { return known.word }
        return nil
    }

    /// The sections' letter: the unit they name themselves by — or the
    /// grantha's own for the texts whose sections are their topics, which
    /// name no unit and whose compounds may hold a unit's letters by accident
    /// ("उपपाद" holding "पाद").
    static func sectionLetter(_ names: [String], bookId: String) -> String? {
        switch bookId {
        case "vivekachudamani", "advaitasiddhi", "siddhantalesha":
            return letter(of: "प्रकरण")
        default:
            break
        }
        for name in names {
            if let unit = unit(in: name) { return letter(of: unit) }
        }
        return nil
    }

    /// The verses' letter: the unit a heading names after `•` ("… • सूत्रम्
    /// १२" → सूत्र), or the one it opens with ("श्लोकः १" → श्लोक); a heading
    /// that names none falls back to its section's letter, then its chapter's.
    static func verseLetter(_ headings: [String], section: String?, chapter: String) -> String {
        for heading in headings {
            let parts = heading.components(separatedBy: "•")
            guard parts.count > 1, let unit = unit(in: parts[1]) else { continue }
            return letter(of: unit)
        }
        for heading in headings {
            // A heading that is its own label — "श्लोकः १" — is a unit with
            // its number; a topic's heading is a long compound that may hold
            // a unit's letters by accident ("उपपादम्" holding "पाद"), so only
            // a word that *is* the unit counts here.
            let first = heading.split(separator: " ").first.map(String.init) ?? heading
            if let unit = labelUnit(first) { return letter(of: unit) }
        }
        return section ?? chapter
    }

    /// The word the grantha calls one verse by — "सूत्रम्", "मन्त्रः", "श्लोकः"
    /// — from a heading that names it, or the grantha's own unit when no
    /// heading does.
    static func verseWord(_ headings: [String], fallback: String) -> String {
        for heading in headings {
            let parts = heading.components(separatedBy: "•")
            guard parts.count > 1 else { continue }
            let words = parts[1].split(separator: " ").map(String.init)
            if let word = words.first(where: { unit(in: $0) != nil }) { return word }
        }
        for heading in headings {
            let first = heading.split(separator: " ").first.map(String.init) ?? heading
            if unit(in: first) != nil { return first }
        }
        return fallback
    }

    /// The number a verse's heading carries — the last number it holds, as a
    /// sūtra or a mantra is labelled ("… • सूत्रम् १२" → १२, "… (२)" → २) —
    /// and nil for a heading that carries none (a section's opening, or a
    /// topic's first paragraph).
    static func verseNumber(of heading: String) -> String? {
        var number: String?
        var current = ""
        for scalar in heading.unicodeScalars {
            if devaDigits.contains(scalar) {
                current.unicodeScalars.append(scalar)
            } else if !current.isEmpty {
                number = current
                current = ""
            }
        }
        if !current.isEmpty { number = current }
        return number
    }

    /// The number a section's name is known by: the ordinal it opens with
    /// ("प्रथमः पादः" → १) or the number it holds ("१. गुरुनमस्कारः" → १) —
    /// and nil for a section that is only introduced ("प्रास्ताविकम्"), whose
    /// box is a dot.
    static func number(of name: String) -> String? {
        let scalars = Array(name.unicodeScalars)
        for ordinal in ordinals where scalars.starts(with: ordinal.word.unicodeScalars) {
            return ordinal.number
        }
        if let found = name.first(where: { $0.unicodeScalars.allSatisfy { devaDigits.contains($0) } }) {
            return String(found)
        }
        return nil
    }
}
