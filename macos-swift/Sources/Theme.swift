import SwiftUI

struct AppPalette {
    let bg: Color
    let card: Color
    let text: Color
    let muted: Color
    let accent: Color
    let accentFill: Color
    let accentSoft: Color
    let border: Color
    let bhashyaBg: Color
    let isDark: Bool

    static func resolve(mode: String, warmth: Double, systemScheme: ColorScheme) -> AppPalette {
        let effective: String
        if mode == "system" {
            effective = (systemScheme == .dark) ? "dark" : "light"
        } else {
            effective = mode
        }

        switch effective {
        case "sepia":
            let lerp: (Double, Double) -> Double = { a, b in (a + (b - a) * warmth) / 255.0 }
            return AppPalette(
                bg: Color(red: lerp(251, 237), green: lerp(246, 224), blue: lerp(236, 200)),
                card: Color(red: lerp(255, 245), green: lerp(253, 235), blue: lerp(248, 214)),
                text: Color(red: 0x26 / 255.0, green: 0x1c / 255.0, blue: 0x14 / 255.0),
                muted: Color(red: 0x59 / 255.0, green: 0x46 / 255.0, blue: 0x36 / 255.0),
                accent: Color(red: 0x8b / 255.0, green: 0x45 / 255.0, blue: 0x13 / 255.0),
                accentFill: Color(red: 0x7a / 255.0, green: 0x3b / 255.0, blue: 0x0f / 255.0),
                accentSoft: Color(red: 0x8b / 255.0, green: 0x45 / 255.0, blue: 0x13 / 255.0, opacity: 0.12),
                border: Color(red: 0xdf / 255.0, green: 0xd0 / 255.0, blue: 0xb6 / 255.0),
                bhashyaBg: Color(red: 0x8b / 255.0, green: 0x45 / 255.0, blue: 0x13 / 255.0, opacity: 0.08),
                isDark: false
            )
        case "dark":
            return AppPalette(
                bg: Color(red: 0x12 / 255.0, green: 0x12 / 255.0, blue: 0x12 / 255.0),
                card: Color(red: 0x1d / 255.0, green: 0x1c / 255.0, blue: 0x1a / 255.0),
                text: Color(red: 0xef / 255.0, green: 0xea / 255.0, blue: 0xe0 / 255.0),
                muted: Color(red: 0xc8 / 255.0, green: 0xbf / 255.0, blue: 0xb0 / 255.0),
                accent: Color(red: 0xea / 255.0, green: 0xb6 / 255.0, blue: 0x76 / 255.0),
                accentFill: Color(red: 0x8b / 255.0, green: 0x4b / 255.0, blue: 0x16 / 255.0),
                accentSoft: Color(red: 0xea / 255.0, green: 0xb6 / 255.0, blue: 0x76 / 255.0, opacity: 0.15),
                border: Color(red: 0x36 / 255.0, green: 0x32 / 255.0, blue: 0x2d / 255.0),
                bhashyaBg: Color(red: 0xea / 255.0, green: 0xb6 / 255.0, blue: 0x76 / 255.0, opacity: 0.10),
                isDark: true
            )
        default: // light
            return AppPalette(
                bg: Color(red: 0xf7 / 255.0, green: 0xf6 / 255.0, blue: 0xf2 / 255.0),
                card: .white,
                text: Color(red: 0x1c / 255.0, green: 0x19 / 255.0, blue: 0x17 / 255.0),
                muted: Color(red: 0x4f / 255.0, green: 0x4a / 255.0, blue: 0x45 / 255.0),
                accent: Color(red: 0x7c / 255.0, green: 0x3a / 255.0, blue: 0x12 / 255.0),
                accentFill: Color(red: 0x6b / 255.0, green: 0x30 / 255.0, blue: 0x0e / 255.0),
                accentSoft: Color(red: 0x7c / 255.0, green: 0x3a / 255.0, blue: 0x12 / 255.0, opacity: 0.10),
                border: Color(red: 0xe0 / 255.0, green: 0xdc / 255.0, blue: 0xd5 / 255.0),
                bhashyaBg: Color(red: 0x7c / 255.0, green: 0x3a / 255.0, blue: 0x12 / 255.0, opacity: 0.07),
                isDark: false
            )
        }
    }
}

/// The two faces the scripture can be set in: the bundled Eczar serif
/// (drawn for both Devanagari and Latin, four weights, and with the
/// classical visarga — the head-line breaks above the two dots) and the
/// device's own Devanagari. `scripture` is which one the reader chose for the
/// page; the chrome keeps the device's face either way, so only the reading
/// text changes.
enum GranthaFace {
    static let serif = "Eczar"
    static let device = "Kohinoor Devanagari"
    static var scripture: String = serif
}

/// Reading text: the face chosen for the page.
func devaFont(_ size: CGFloat, weight: Font.Weight = .regular) -> Font {
    Font.custom(GranthaFace.scripture, size: size).weight(weight)
}

/// Chrome: the device's own Devanagari, whatever the page is set in.
func chromeFont(_ size: CGFloat, weight: Font.Weight = .regular) -> Font {
    Font.custom(GranthaFace.device, size: size).weight(weight)
}
