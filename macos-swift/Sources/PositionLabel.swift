import Foundation

/// Where reading stopped, short enough for one line of the library:
/// `१ अ. · १ ब्र. · २ मं.`
///
/// The heading already names the inner unit and the verse — "प्रथमं ब्राह्मणम् •
/// मन्त्रः २" — so the verse is never added twice; a heading with no verse
/// simply reads shorter. Whichever part a text has nothing for is left out.
enum PositionLabel {
    /// The unit words as a heading holds them, and how they are shortened.
    private static let units: [String: String] = [
        "ब्राह्मणम्": "ब्र.", "खण्डः": "ख.", "कण्डः": "क.", "पादः": "प.",
        "मन्त्रः": "मं.", "सूत्रम्": "सू.", "श्लोकः": "श्लो.", "अनुवाकः": "अनु.",
        "विभागः": "वि.", "वर्णकम्": "व.", "वल्ली": "व.", "प्रकरणम्": "प्र.",
        "परिच्छेदः": "परि.",
    ]

    /// The ordinal a heading starts with, and the digit it becomes.
    private static let ordinals: [(String, String)] = [
        ("प्रथम", "१"), ("द्वितीय", "२"), ("तृतीय", "३"), ("चतुर्थ", "४"), ("पञ्चम", "५"),
        ("षष्ठ", "६"), ("सप्तम", "७"), ("अष्टम", "८"), ("नवम", "९"), ("दशम", "१०"),
        ("एकादश", "११"), ("द्वादश", "१२"), ("त्रयोदश", "१३"), ("चतुर्दश", "१४"),
        ("पञ्चदश", "१५"), ("षोडश", "१६"),
    ]

    private static func deva(_ value: Int) -> String {
        let digits: [Character] = ["०", "१", "२", "३", "४", "५", "६", "७", "८", "९"]
        return String(String(value).map { ch in
            guard let ascii = ch.asciiValue, ascii >= 48, ascii <= 57 else { return ch }
            return digits[Int(ascii - 48)]
        })
    }

    /// One part of a heading, shortened: "प्रथमं ब्राह्मणम्" → "१ ब्र.".
    private static func shorten(_ part: String) -> String {
        var words = part.trimmingCharacters(in: .whitespaces).split(separator: " ").map(String.init)
        guard !words.isEmpty else { return "" }
        if let ordinal = ordinals.first(where: { words[0].hasPrefix($0.0) }) {
            words[0] = ordinal.1
        }
        if let unit = units[words[words.count - 1]] {
            words[words.count - 1] = unit
        }
        return words.joined(separator: " ")
    }

    static func sa(chapterNumber: Int, chapterUnit: String, heading: String) -> String {
        var parts = ["\(deva(chapterNumber)) \(units[chapterUnit] ?? chapterUnit)"]
        for part in heading.components(separatedBy: "•") {
            let shortened = shorten(part)
            if !shortened.isEmpty { parts.append(shortened) }
        }
        return parts.joined(separator: " · ")
    }
}
