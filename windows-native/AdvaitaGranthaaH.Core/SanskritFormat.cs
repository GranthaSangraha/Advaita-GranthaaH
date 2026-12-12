using System.Text;

namespace AdvaitaGranthaaH.Core;

public static class SanskritFormat
{
    private static readonly char[] Digits = ['०', '१', '२', '३', '४', '५', '६', '७', '८', '९'];

    public static string ToDevaNum(int value) => ToDevaNum(value.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public static string ToDevaNum(string value)
    {
        if (string.IsNullOrEmpty(value)) return value;
        var sb = new StringBuilder(value.Length);
        foreach (char ch in value)
        {
            if (ch >= '0' && ch <= '9')
            {
                sb.Append(Digits[ch - '0']);
            }
            else
            {
                sb.Append(ch);
            }
        }
        return sb.ToString();
    }

    public static (string Singular, string Plural) DivisionTerms(string bookId, string collection)
    {
        if (bookId == "vishnu_sahasranama")
        {
            return ("विभागः", "विभागाः");
        }
        if (collection == "stotra")
        {
            return ("स्तोत्रम्", "स्तोत्राणि");
        }

        return bookId switch
        {
            "isha" or "vivekachudamani" or "sarvavedanta_siddhanta" => ("विभागः", "विभागाः"),
            "kena_pada" or "kena_vakya" => ("खण्डः", "खण्डाः"),
            "prashna" => ("प्रश्नः", "प्रश्नाः"),
            "mundaka" => ("मुण्डकम्", "मुण्डकानि"),
            "mandukya" or "aparokshanubhuti" or "shatashloki" or "hastamalakiya_bhashya"
                or "vedantasara" or "hastamalakiyam" or "shrutisarasamuddharanam" => ("प्रकरणम्", "प्रकरणानि"),
            "taittiriya" => ("वल्ली", "वल्ल्यः"),
            "vedantaparibhasha" or "advaitasiddhi" or "siddhantalesha" => ("परिच्छेदः", "परिच्छेदाः"),
            "vivaranaprameya" => ("सूत्रम्", "सूत्राणि"),
            _ => ("अध्यायः", "अध्यायाः")
        };
    }

    /// <summary>The verse number a mūla ends with ("… ॥१२॥"), or null.</summary>
    public static string? TrailingVerseNumber(string moola)
    {
        if (string.IsNullOrWhiteSpace(moola)) return null;
        var match = System.Text.RegularExpressions.Regex.Match(moola.Trim(), "[०-९]+\\s*॥\\s*$");
        if (!match.Success) return null;
        var digits = new string(match.Value.Where(c => c >= '०' && c <= '९').ToArray());
        return digits.Length == 0 ? null : digits;
    }

    /// <summary>The text's own word for one verse: a sūtra in the Brahma
    /// Sūtras, a śloka in the Gītā and the stotras, a mantra elsewhere.</summary>
    public static string VerseUnit(string bookId, string collection)
    {
        if (bookId == "brahmasutra") return "सूत्रम्";
        if (bookId == "gita" || collection == "stotra") return "श्लोकः";
        return "मन्त्रः";
    }

    /// <summary>Where reading stopped, in the grantha's own units:
    /// "तृतीयोऽध्यायः · तृतीयं ब्राह्मणम् · मन्त्रः १२".</summary>
    public static string PositionLabel(string chapterTitle, string heading, string moola, string verseUnit)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(chapterTitle)) parts.Add(chapterTitle);
        if (!string.IsNullOrWhiteSpace(heading)) parts.Add(heading);
        if (TrailingVerseNumber(moola) is { } number) parts.Add($"{verseUnit} {number}");
        return string.Join(" · ", parts);
    }

    public static string FormatDivisionCount(string bookId, string collection, int count, bool english = false)
    {
        if (english)
        {
            var (esg, epl) = EnglishDivisionTerms(bookId, collection);
            return $"{count} {(count == 1 ? esg : epl)}";
        }
        var (sg, pl) = DivisionTerms(bookId, collection);
        return $"{ToDevaNum(count)} {(count == 1 ? sg : pl)}";
    }

    public static string FormatDivisionItem(string bookId, string collection, int number, bool english = false)
    {
        if (english)
        {
            var (esg, _) = EnglishDivisionTerms(bookId, collection);
            return $"{char.ToUpperInvariant(esg[0])}{esg[1..]} {number}";
        }
        var (sg, _) = DivisionTerms(bookId, collection);
        return $"{sg} {ToDevaNum(number)}";
    }

    /// <summary>English names for the divisions the Sanskrit labels distinguish.</summary>
    public static (string Singular, string Plural) EnglishDivisionTerms(string bookId, string collection)
    {
        var (sg, _) = DivisionTerms(bookId, collection);
        return sg switch
        {
            "अध्यायः" => ("chapter", "chapters"),
            "विभागः" => ("part", "parts"),
            "खण्डः" => ("section", "sections"),
            "प्रश्नः" => ("question", "questions"),
            "मुण्डकम्" => ("mundaka", "mundakas"),
            "प्रकरणम्" => ("section", "sections"),
            "वल्ली" => ("valli", "vallis"),
            "परिच्छेदः" => ("chapter", "chapters"),
            "सूत्रम्" => ("sutra", "sutras"),
            "स्तोत्रम्" => ("hymn", "hymns"),
            _ => ("section", "sections")
        };
    }
}

public static class DevaChunker
{
    public static IReadOnlyList<string> ChunkText(string text, int maxLen = 2000)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLen)
        {
            return [text];
        }

        var result = new List<string>();
        var paragraphs = text.Split(["\n\n"], StringSplitOptions.None);
        foreach (var para in paragraphs)
        {
            if (para.Length <= maxLen)
            {
                result.Add(para);
                continue;
            }

            var lines = para.Split('\n');
            foreach (var line in lines)
            {
                if (line.Length <= maxLen)
                {
                    result.Add(line);
                    continue;
                }

                var current = new StringBuilder();
                var parts = line.Split(["। "], StringSplitOptions.None);
                for (int i = 0; i < parts.Length; i++)
                {
                    var piece = i < parts.Length - 1 ? parts[i] + "।" : parts[i];
                    if (current.Length + piece.Length > 1800 && current.Length > 0)
                    {
                        result.Add(current.ToString());
                        current.Clear();
                        current.Append(piece);
                    }
                    else
                    {
                        if (current.Length > 0) current.Append(' ');
                        current.Append(piece);
                    }
                }

                if (current.Length > 0)
                {
                    result.Add(current.ToString());
                }
            }
        }

        return result;
    }
}
