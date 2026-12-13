namespace AdvaitaGranthaaH.Core;

/// <summary>
/// The contents pane's letters and numbers.
///
/// Every level of the pane is a Devanagari letter for the grantha's own unit —
/// अ for an adhyāya, ब्र. for a brāhmaṇa, पा for a pāda, ख for a khaṇḍa, प्र for
/// a prakaraṇa — with the numbers it holds beside it. The corpus names the unit
/// itself (a section's own words, a verse's heading after •), so the letters
/// come from the text and are right for all forty granthas, as on the Mac.
/// </summary>
public static class PaneLabels
{
    /// <summary>Every unit a chapter, a section or a verse is counted in.</summary>
    private static readonly (string Word, string Letter)[] Units =
    [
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
    ];

    /// <summary>The ordinal a section's name opens with, and its number.</summary>
    private static readonly (string Word, string Number)[] Ordinals =
    [
        ("प्रथम", "१"), ("द्वितीय", "२"), ("तृतीय", "३"), ("चतुर्थ", "४"),
        ("पञ्चम", "५"), ("षष्ठ", "६"), ("सप्तम", "७"), ("अष्टम", "८"),
        ("नवम", "९"), ("दशम", "१०"), ("एकादश", "११"), ("द्वादश", "१२"),
        ("त्रयोदश", "१३"), ("चतुर्दश", "१४"), ("पञ्चदश", "१५"), ("षोडश", "१६"),
        ("सप्तदश", "१७"), ("अष्टादश", "१८"), ("एकोनविंश", "१९"), ("विंश", "२०"),
    ];

    /// <summary>The books whose sections are their topics and name no unit.</summary>
    private static readonly HashSet<string> TopicBooks =
        ["vivekachudamani", "advaitasiddhi", "siddhantalesha"];

    private static bool IsDevaDigit(char ch) => ch >= '०' && ch <= '९';

    /// <summary>The letter a unit is written as, or its first letter.</summary>
    public static string Letter(string unit)
    {
        foreach (var (word, letter) in Units)
        {
            if (unit.Contains(word, StringComparison.Ordinal)) return letter;
        }
        return unit.Length > 0 ? unit[..1] : "";
    }

    /// <summary>The unit a word <i>is</i> ("श्लोकः" → श्लोक, with the visarga it
    /// carries), or null when the word is some other.</summary>
    private static string? LabelUnit(string word)
    {
        foreach (var (unit, _) in Units)
        {
            if (word.Length == unit.Length && word.StartsWith(unit, StringComparison.Ordinal)) return unit;
            if (word.Length == unit.Length + 1 && word.StartsWith(unit, StringComparison.Ordinal)) return unit;
        }
        return null;
    }

    /// <summary>The first unit named inside a text ("प्रथमः पादः" → पाद).</summary>
    public static string? UnitIn(string text)
    {
        foreach (var (word, _) in Units)
        {
            if (text.Contains(word, StringComparison.Ordinal)) return word;
        }
        return null;
    }

    /// <summary>The number a verse's heading carries — the last one it holds, as
    /// a sūtra or a mantra is labelled — or null for a heading with none.</summary>
    public static string? VerseNumber(string heading)
    {
        string? number = null;
        var current = new System.Text.StringBuilder();
        foreach (char ch in heading)
        {
            if (IsDevaDigit(ch))
            {
                current.Append(ch);
            }
            else if (current.Length > 0)
            {
                number = current.ToString();
                current.Clear();
            }
        }
        if (current.Length > 0) number = current.ToString();
        return number;
    }

    /// <summary>The number a section's name is known by — the ordinal it opens
    /// with, or the number it holds — and null for one that is only introduced.</summary>
    public static string? SectionNumber(string name)
    {
        foreach (var (word, number) in Ordinals)
        {
            if (name.StartsWith(word, StringComparison.Ordinal)) return number;
        }
        foreach (char ch in name)
        {
            if (IsDevaDigit(ch)) return ch.ToString();
        }
        return null;
    }

    /// <summary>The sections' letter: the unit they name themselves by, or the
    /// grantha's own for the texts whose sections are their topics.</summary>
    public static string? SectionLetter(IReadOnlyList<string> names, string bookId)
    {
        if (TopicBooks.Contains(bookId)) return Letter("प्रकरण");
        foreach (var name in names)
        {
            var unit = UnitIn(name);
            if (unit is not null) return Letter(unit);
        }
        return null;
    }

    /// <summary>The verses' letter: the unit a heading names after • or opens
    /// with; a heading that names none falls back to its section, then its
    /// chapter.</summary>
    public static string VerseLetter(IReadOnlyList<string> headings, string? section, string chapter)
    {
        foreach (var heading in headings)
        {
            int at = heading.IndexOf('•');
            if (at < 0) continue;
            var unit = UnitIn(heading[(at + 1)..]);
            if (unit is not null) return Letter(unit);
        }
        foreach (var heading in headings)
        {
            int space = heading.IndexOf(' ');
            var first = space < 0 ? heading : heading[..space];
            var unit = LabelUnit(first);
            if (unit is not null) return Letter(unit);
        }
        return section ?? chapter;
    }

    /// <summary>The word the grantha calls one verse by — सूत्रम्, मन्त्रः,
    /// श्लोकः — from a heading that names it, or the grantha's own unit.</summary>
    public static string VerseWord(IReadOnlyList<string> headings, string fallback)
    {
        foreach (var heading in headings)
        {
            int at = heading.IndexOf('•');
            if (at < 0) continue;
            var part = heading[(at + 1)..].Trim();
            var unit = UnitIn(part);
            if (unit is null) continue;
            foreach (var word in part.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (word.StartsWith(unit, StringComparison.Ordinal)) return word;
            }
            return unit;
        }
        foreach (var heading in headings)
        {
            int space = heading.IndexOf(' ');
            var first = space < 0 ? heading : heading[..space];
            if (LabelUnit(first) is not null) return first;
        }
        return fallback;
    }
}
