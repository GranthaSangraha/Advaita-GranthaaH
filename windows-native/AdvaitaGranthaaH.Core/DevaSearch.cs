namespace AdvaitaGranthaaH.Core;

/// <summary>
/// Where a query occurs in a field, compared code unit by code unit.
///
/// String.IndexOf with any comparison option treats some Devanagari sequences
/// as canonically equivalent — `ब्रह्मे` was missed in `ब्रह्म` contexts on
/// macOS the same way — and a grapheme-based search cannot match `ब्रह्म`
/// inside `ब्रह्मो`. Comparing char by char (with only ASCII case folding,
/// as the macOS and Android readers do) avoids both. Indices are UTF-16
/// code-unit indices, the same units <see cref="string"/> uses everywhere.
/// </summary>
public static class DevaSearch
{
    public static IReadOnlyList<(int Index, int Length)> Ranges(string text, string query)
    {
        var result = new List<(int, int)>();
        if (string.IsNullOrEmpty(query) || text.Length < query.Length) return result;

        int i = 0;
        while (i <= text.Length - query.Length)
        {
            if (Fold(text[i]) == Fold(query[0]))
            {
                int k = 1;
                while (k < query.Length && Fold(text[i + k]) == Fold(query[k])) k++;
                if (k == query.Length)
                {
                    result.Add((i, query.Length));
                    i += query.Length;
                    continue;
                }
            }
            i++;
        }
        return result;
    }

    /// <summary>Case folding for the Latin letters only; Devanagari has no case.</summary>
    private static char Fold(char c) => c is >= 'A' and <= 'Z' ? (char)(c + 32) : c;
}
