import Foundation

/// How a bhāṣya or a ṭīkā is cut into the pieces the reader draws.
///
/// A long text is drawn a piece at a time because SwiftUI's `Text` loses its
/// conjunct shaping past a few thousand characters. Those pieces are also what a
/// search hit is opened on, so the reader and the search have to cut a text the
/// same way: this is the one place that decides it.
enum DevaChunks {
    /// Longest piece drawn at once, and the shorter one used inside a paragraph
    /// that is longer than that.
    static let maxChunk = 2000
    static let maxPiece = 1800

    static func split(_ text: String) -> [(paragraph: Int, text: String)] {
        var result: [(Int, String)] = []
        let paragraphs = text.components(separatedBy: "\n\n")
        for (paragraph, raw) in paragraphs.enumerated() {
            if raw.count <= maxChunk {
                result.append((paragraph, raw))
                continue
            }
            for line in raw.components(separatedBy: "\n") {
                if line.count <= maxChunk {
                    result.append((paragraph, line))
                    continue
                }
                var current = ""
                var currentCount = 0
                let parts = line.components(separatedBy: "। ")
                for (i, part) in parts.enumerated() {
                    let piece = (i < parts.count - 1) ? (part + "।") : part
                    let pieceCount = piece.count
                    if currentCount + pieceCount > maxPiece && !current.isEmpty {
                        result.append((paragraph, current))
                        current = piece
                        currentCount = pieceCount
                    } else {
                        if current.isEmpty {
                            current = piece
                            currentCount = pieceCount
                        } else {
                            current += " " + piece
                            currentCount += 1 + pieceCount
                        }
                    }
                }
                if !current.isEmpty {
                    result.append((paragraph, current))
                }
            }
        }
        return result
    }

    /// The piece holding the `occurrence`-th match of `query` in `text`, as the
    /// reader numbers the pieces, and how far into that piece the match sits
    /// (0 at its first character, 1 at its last).
    ///
    /// The match is counted the way the search counted it, code unit by code
    /// unit, so the piece named here is the one the reader marked and the
    /// fraction puts the word itself in the middle of the page rather than the
    /// verse or the piece it stands in.
    static func piece(
        holding occurrence: Int,
        of query: String,
        in text: String
    ) -> (index: Int, fraction: Double)? {
        var seen = 0
        for (index, piece) in split(text).enumerated() {
            let ranges = DevaSearch.ranges(in: piece.text, query: query)
            if occurrence < seen + ranges.count {
                let found = ranges[occurrence - seen]
                let length = max(1, (piece.text as NSString).length)
                let middle = Double(found.location) + Double(found.length) / 2
                return (index, min(0.85, max(0.15, middle / Double(length))))
            }
            seen += ranges.count
        }
        return nil
    }
}
