import Foundation

/// Where reading stopped, in the grantha's own units.
///
/// A chapter's title, the inner unit its heading names, and the verse with its
/// number — `तृतीयोऽध्यायः · तृतीयं ब्राह्मणम् · मन्त्रः १२` — so a bar is
/// never the only thing the library says about a grantha. Whichever part a text
/// does not have is left out, so a prose work reads as its chapter and section,
/// and a verse without a number as its chapter and heading.
enum PositionLabel {
    /// The verse number a mūla ends with (`… ॥१२॥`), or nil when it has none.
    static func verseNumber(in moola: String) -> String? {
        let text = moola.trimmingCharacters(in: .whitespacesAndNewlines) as NSString
        let pattern = "[०-९]+\\s*॥\\s*$"
        guard let regex = try? NSRegularExpression(pattern: pattern) else { return nil }
        let range = NSRange(location: 0, length: text.length)
        guard let found = regex.firstMatch(in: moola, range: range) else { return nil }
        let digits = text.substring(with: found.range).filter { ("०"..."९").contains($0) }
        return digits.isEmpty ? nil : digits
    }

    /// The text's own word for one verse: a sūtra in the Brahma Sūtras, a
    /// śloka in the Gītā and the stotras, a mantra in the Upaniṣads and the
    /// prose works.
    static func verseUnit(bookId: String, collection: String) -> String {
        if bookId == "brahmasutra" { return "सूत्रम्" }
        if bookId == "gita" || collection == "stotra" { return "श्लोकः" }
        return "मन्त्रः"
    }

    static func sa(chapterTitle: String, heading: String, moola: String, verseUnit: String) -> String {
        var parts: [String] = []
        if !chapterTitle.isEmpty { parts.append(chapterTitle) }
        if !heading.isEmpty { parts.append(heading) }
        if let number = verseNumber(in: moola) { parts.append("\(verseUnit) \(number)") }
        return parts.joined(separator: " · ")
    }
}
