import Foundation

/// Where reading stopped, said as shortly as it can be:
/// `अ.४ ब्रा. ३ मं. १५` — each unit an abbreviation with its own number.
///
/// The heading already names the inner unit and the verse — "प्रथमं ब्राह्मणम् •
/// मन्त्रः २" — so the verse is never said twice; a heading with no verse
/// reads shorter, and whichever part a text does not have is left out.
enum PositionLabel {
    /// How each unit is cut to a token of the line.
    private static let units: [String: String] = [
        "अध्यायः": "अ.", "ब्राह्मणम्": "ब्रा.", "खण्डः": "ख.", "कण्डः": "क.",
        "पादः": "प.", "मन्त्रः": "मं.", "सूत्रम्": "सू.", "श्लोकः": "श्लो.",
        "अनुवाकः": "अनु.", "विभागः": "वि.", "वर्णकम्": "व.", "वल्ली": "व.",
        "प्रकरणम्": "प्र.", "परिच्छेदः": "परि.", "उपनिषद्": "उ.",
    ]

    /// The ordinal a heading starts with, and the digit it becomes.
    private static let ordinals: [(String, String)] = [
        ("प्रथम", "१"), ("द्वितीय", "२"), ("तृतीय", "३"), ("चतुर्थ", "४"), ("पञ्चम", "५"),
        ("षष्ठ", "६"), ("सप्तम", "७"), ("अष्टम", "८"), ("नवम", "९"), ("दशम", "१०"),
        ("एकादश", "११"), ("द्वादश", "१२"), ("त्रयोदश", "१३"), ("चतुर्दश", "१४"),
        ("पञ्चदश", "१५"), ("षोडश", "१६"),
    ]

    private static func deva(_ value: String) -> String {
        let digits: [Character] = ["०", "१", "२", "३", "४", "५", "६", "७", "८", "९"]
        return String(value.map { ch in
            guard let ascii = ch.asciiValue, ascii >= 48, ascii <= 57 else { return ch }
            return digits[Int(ascii - 48)]
        })
    }

    static func sa(chapterNumber: Int, chapterUnit: String, heading: String) -> String {
        var parts = ["\(units[chapterUnit] ?? chapterUnit)\(deva(String(chapterNumber)))"]
        for part in heading.components(separatedBy: "•") {
            let words = part.trimmingCharacters(in: .whitespaces).split(separator: " ").map(String.init)
            if words.isEmpty { continue }
            // The unit can sit anywhere in the part ("मन्त्रः १५"), and the
            // number is either the ordinal it opens with or the digit it holds.
            let number = (ordinals.first { words[0].unicodeScalars.starts(with: $0.0.unicodeScalars) }?.1
                ?? words.first { $0.contains(where: { ("०"..."९").contains($0) }) })
                .map { $0.filter { ("०"..."९").contains($0) } }
            let unit = words.compactMap { units[$0] }.first
            if let unit, let number {
                parts.append("\(unit)\(deva(number))")
            } else if let unit {
                parts.append(unit)
            } else if let number {
                parts.append(deva(number))
            } else {
                parts.append(part.trimmingCharacters(in: .whitespaces))
            }
        }
        return parts.joined(separator: " ")
    }
}
