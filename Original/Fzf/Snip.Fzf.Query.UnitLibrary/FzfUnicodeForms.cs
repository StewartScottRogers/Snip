using System.Text;

namespace Snip.Fzf.Query;

/// <summary>fzf's <c>toNFC</c> and <c>nfdAlt</c>: the Unicode normal forms a normalised query is matched in.</summary>
internal static class FzfUnicodeForms
{
    /// <summary>Composes a query that is already composed or fully decomposed; a mixed query is kept as it is.</summary>
    /// <param name="text">The query.</param>
    /// <returns>The query to parse, and whether its terms get a decomposed alternative.</returns>
    public static (string Text, bool HasAlternative) ToComposed(string text)
    {
        if (Ascii.IsValid(text))
        {
            return (text, true);
        }

        List<int> runes = ToRunes(text);
        List<int>? decomposed = UnicodeNormalization.Decompose(runes);
        if (decomposed is null)
        {
            return (text, false);
        }

        List<int> composed = UnicodeNormalization.Compose(decomposed);
        return composed.SequenceEqual(runes) || decomposed.SequenceEqual(runes) ? (ToText(composed), true) : (text, false);
    }

    /// <summary>The text's canonical decomposition, when it differs from the text.</summary>
    /// <param name="text">A term's text, from a query that <see cref="ToComposed"/> gives an alternative.</param>
    /// <returns>The decomposed text, or <see langword="null"/> when decomposing changes nothing.</returns>
    public static string? DecomposedAlternative(string text)
    {
        if (Ascii.IsValid(text))
        {
            return null;
        }

        List<int> runes = ToRunes(text);
        List<int>? decomposed = UnicodeNormalization.Decompose(runes);
        return decomposed is null || decomposed.SequenceEqual(runes) ? null : ToText(decomposed);
    }

    // An unpaired surrogate counts as U+FFFD, as it does when the query is matched.
    private static List<int> ToRunes(string text)
    {
        List<int> runes = new(text.Length);
        foreach (Rune rune in text.EnumerateRunes())
        {
            runes.Add(rune.Value);
        }

        return runes;
    }

    private static string ToText(List<int> runes)
    {
        StringBuilder text = new(runes.Count);
        foreach (int rune in runes)
        {
            text.Append(char.ConvertFromUtf32(rune));
        }

        return text.ToString();
    }
}
