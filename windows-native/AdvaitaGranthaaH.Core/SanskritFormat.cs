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

    /// <summary>How each unit is cut to a token of the place line.</summary>
    private static readonly Dictionary<string, string> UnitToken = new()
    {
        ["अध्यायः"] = "अ.", ["ब्राह्मणम्"] = "ब्रा.", ["खण्डः"] = "ख.", ["कण्डः"] = "क.",
        ["पादः"] = "प.", ["मन्त्रः"] = "मं.", ["सूत्रम्"] = "सू.", ["श्लोकः"] = "श्लो.",
        ["अनुवाकः"] = "अनु.", ["विभागः"] = "वि.", ["वर्णकम्"] = "व.", ["वल्ली"] = "व.",
        ["प्रकरणम्"] = "प्र.", ["परिच्छेदः"] = "परि.", ["उपनिषद्"] = "उ.",
    };

    /// <summary>The ordinal a heading starts with, and the digit it becomes.</summary>
    private static readonly (string Word, string Digit)[] Ordinals =
    {
        ("प्रथम", "१"), ("द्वितीय", "२"), ("तृतीय", "३"), ("चतुर्थ", "४"), ("पञ्चम", "५"),
        ("षष्ठ", "६"), ("सप्तम", "७"), ("अष्टम", "८"), ("नवम", "९"), ("दशम", "१०"),
        ("एकादश", "११"), ("द्वादश", "१२"), ("त्रयोदश", "१३"), ("चतुर्दश", "१४"),
        ("पञ्चदश", "१५"), ("षोडश", "१६"),
    };

    private static string Deva(string value)
    {
        const string digits = "०१२३४५६७८९";
        return string.Concat(value.Select(c => c is >= '0' and <= '9' ? digits[c - '0'] : c));
    }

    /// <summary>Where reading stopped, said as shortly as it can be:
    /// "अ.४ ब्रा. ३ मं. १५". The heading already names the inner unit and
    /// the verse, so the verse is never said twice.</summary>
    public static string PositionLabel(int chapterNumber, string chapterUnit, string heading)
    {
        string unit = UnitToken.TryGetValue(chapterUnit, out var token) ? token : chapterUnit;
        var parts = new List<string> { $"{unit}{Deva(chapterNumber.ToString())}" };
        foreach (var part in heading.Split('•'))
        {
            var words = part.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) continue;
            string? number = null;
            foreach (var (word, digit) in Ordinals)
            {
                if (words[0].StartsWith(word, StringComparison.Ordinal)) { number = digit; break; }
            }
            number ??= words.FirstOrDefault(w => w.Any(c => c is >= '०' and <= '९'));
            if (number is not null)
            {
                number = new string(number.Where(c => c is >= '०' and <= '९').ToArray());
            }
            // The unit can sit anywhere in the part ("मन्त्रः १५").
            string? inner = null;
            foreach (var word in words)
            {
                if (!UnitToken.TryGetValue(word, out inner)) continue;
                break;
            }
            if (inner is not null && number is not null) parts.Add($"{inner}{Deva(number)}");
            else if (inner is not null) parts.Add(inner);
            else if (number is not null) parts.Add(Deva(number));
            else parts.Add(part.Trim());
        }
        return string.Join(" ", parts);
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

/// <summary>
/// How a bhāṣya or a ṭīkā is cut into the pieces the reader draws: slices of
/// at most 1600 characters, each made of whole chunks. The reader and the
/// search cut a text the same way — this is the one place that decides it —
/// so a hit can name the very chunk that holds its occurrence.
/// </summary>
public sealed record ProseSlice(IReadOnlyList<string> Paragraphs);

public static class ProseSlicer
{
    public static IReadOnlyList<ProseSlice> Slice(string text, int maxCharsPerSlice = 1600)
    {
        if (string.IsNullOrEmpty(text)) return [];
        var rawChunks = DevaChunker.ChunkText(text, maxCharsPerSlice);
        var slices = new List<ProseSlice>();
        var current = new List<string>();
        int currentLen = 0;

        foreach (var chunk in rawChunks)
        {
            if (current.Count > 0 && (currentLen + chunk.Length > maxCharsPerSlice || current.Count >= 6))
            {
                slices.Add(new ProseSlice(current));
                current = [];
                currentLen = 0;
            }
            current.Add(chunk);
            currentLen += chunk.Length;
        }

        if (current.Count > 0)
        {
            slices.Add(new ProseSlice(current));
        }

        return slices;
    }
}
