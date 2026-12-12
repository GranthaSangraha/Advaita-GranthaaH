import SwiftUI

/// The two interface languages. The text itself (moola, bhashya, teeka,
/// titles, chapter names) is always Devanagari — only the chrome switches.
enum UILanguage: String, CaseIterable {
    case sa
    case en

    var label: String {
        self == .sa ? t("संस्कृतम्", "Sanskrit") : "English"
    }
}

enum L10n {
    /// Set once from prefs at launch and again when the user switches.
    static var current: UILanguage = .sa

    static func set(_ language: UILanguage) {
        current = language
    }
}

/// The one bit of chrome that is language-specific.
func t(_ sa: String, _ en: String) -> String {
    L10n.current == .sa ? sa : en
}

/// Chrome numbers: Devanagari digits in Sanskrit, Latin digits in English.
func num(_ value: Int) -> String {
    L10n.current == .sa ? SanskritFormat.toDevaNum(value) : String(value)
}

func num(_ value: String) -> String {
    L10n.current == .sa ? SanskritFormat.toDevaNum(value) : value
}

/// Font for chrome. Reading text keeps `devaFont` in every mode.
func uiFont(_ size: CGFloat, weight: Font.Weight = .regular) -> Font {
    if L10n.current == .en {
        return .system(size: size, weight: weight)
    }
    return chromeFont(size, weight: weight)
}

func collectionLabel(_ id: String) -> String {
    switch id {
    case "prasthana": return t("प्रस्थानत्रयी", "Prasthanatrayi")
    case "prakarana": return t("प्रकरणग्रन्थाः", "Prakarana Granthas")
    case "stotra": return t("स्तोत्राणि", "Stotras")
    case "shishya": return t("शिष्यग्रन्थाः", "Disciple Works")
    default: return id
    }
}

/// The second line of a library header: a credit when the whole section shares
/// one author, otherwise a plain "Various authors" so every section keeps the
/// same two-line rhythm. Both languages use the same muted style.
func sectionCredit(for collection: String, books: [BookSummary], lang: UILanguage) -> String {
    let authors = Set(books.filter { !$0.authorSa.isEmpty }.map(\.authorSa))
    if authors.count > 1 {
        return lang == .sa ? "विविधाः आचार्याः" : "Various authors"
    }
    guard let author = authors.first else { return "" }
    if lang == .sa {
        if collection == "prasthana", author == "श्रीशङ्करभगवत्पूज्यपादाः" {
            return "शाङ्करभाष्यसहितम्"
        }
        return author
    }
    if author == "श्रीशङ्करभगवत्पूज्यपादाः" {
        return collection == "prasthana" ? "With Adi Shankara’s commentary" : "By Adi Shankara"
    }
    return author
}

extension Notification.Name {
    static let uiLanguageChanged = Notification.Name("ag.uiLanguageChanged")
}
