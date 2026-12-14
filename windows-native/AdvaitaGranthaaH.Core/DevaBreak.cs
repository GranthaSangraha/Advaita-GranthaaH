using System.Text;

namespace AdvaitaGranthaaH.Core;

/// <summary>
/// Where a line may break inside a long compound.
///
/// A Sanskrit compound can be wider than a whole line, and WPF then moves it
/// down whole — the short word before it is left alone on a nearly empty line.
/// A zero-width space between two clusters is a break opportunity WPF will
/// use, and a soft hyphen prints a hyphen at such a break, as English does.
/// Both are invisible, and neither reaches the corpus: this is the drawn
/// string only (selectable text keeps the raw words).
///
/// Only words longer than the narrowest line get the marks, so ordinary words
/// are never cut. This is the same rule the macOS reader draws with
/// (<c>DevaBreak.swift</c>).
/// </summary>
public static class DevaBreak
{
    private const int BreakableFrom = 24;
    private const string Marks = "\u200B\u00AD";

    public static string Breakable(string text)
    {
        if (text.Length < BreakableFrom) return text;

        var sb = new StringBuilder(text.Length + text.Length / 10);
        int i = 0;
        while (i < text.Length)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                sb.Append(text[i]);
                i++;
                continue;
            }
            int end = i;
            while (end < text.Length && !char.IsWhiteSpace(text[end])) end++;
            sb.Append(text[i]);
            if (end - i >= BreakableFrom)
            {
                for (int k = i + 1; k < end; k++)
                {
                    if (CanBreak(text, k)) sb.Append(Marks);
                    sb.Append(text[k]);
                }
            }
            else
            {
                sb.Append(text.AsSpan(i + 1, end - i - 1));
            }
            i = end;
        }
        return sb.ToString();
    }

    /// <summary>A consonant that does not hang off the one before it starts a new cluster.</summary>
    private static bool CanBreak(string text, int index)
    {
        char c = text[index];
        if (c < '\u0915' || c > '\u0939' || c == '\u093D') return false;
        char previous = text[index - 1];
        return previous != '\u094D' && previous != '\u200C' && previous != '\u200D';
    }
}
