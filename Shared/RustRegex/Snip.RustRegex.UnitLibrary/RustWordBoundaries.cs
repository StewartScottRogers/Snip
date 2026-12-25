namespace Snip.RustRegex;

/// <summary>
/// The regex crate's word boundary escapes that .NET lacks, <c>\b{start}</c>, <c>\b{end}</c>,
/// <c>\b{start-half}</c>, <c>\b{end-half}</c>, <c>\&lt;</c> and <c>\&gt;</c>, read as .NET look-arounds.
/// </summary>
internal static class RustWordBoundaries
{
    private const string WordStart = "\\b(?=\\w)";
    private const string WordEnd = "\\b(?<=\\w)";

    private static readonly Dictionary<string, string> Special = new(StringComparer.Ordinal)
    {
        ["start"] = WordStart,
        ["end"] = WordEnd,
        ["start-half"] = "(?<!\\w)",
        ["end-half"] = "(?!\\w)",
    };

    private static readonly Dictionary<char, string> Edges = new()
    {
        ['<'] = WordStart,
        ['>'] = WordEnd,
    };

    /// <summary>Writes an assertion with the word characters of the regex crate (<see cref="RustWordCharacters"/>).</summary>
    /// <param name="assertion">What <see cref="ReadEdge"/> or <see cref="ReadSpecial"/> gave.</param>
    public static string Extend(string assertion) => assertion
        .Replace(WordStart, "(?<!\\w)(?=\\w)", StringComparison.Ordinal)
        .Replace(WordEnd, "(?<=\\w)(?!\\w)", StringComparison.Ordinal)
        .Replace("\\w", RustWordCharacters.Word, StringComparison.Ordinal);

    /// <summary>
    /// Reads the <c>\&lt;</c> or <c>\&gt;</c> at <paramref name="index"/>, moving <paramref name="index"/> past it.
    /// </summary>
    /// <returns>Its .NET assertion, or <see langword="null"/> for any other escape, <paramref name="index"/> unmoved.</returns>
    public static string? ReadEdge(string pattern, ref int index)
    {
        if (!Edges.TryGetValue(pattern[index + 1], out string? assertion))
        {
            return null;
        }

        index += 2;
        return assertion;
    }

    /// <summary>
    /// Reads the special word boundary whose <c>\b{</c> is at <paramref name="index"/>, moving
    /// <paramref name="index"/> past it. A name the regex crate does not know, or no closing brace, is refused.
    /// </summary>
    /// <returns>
    /// Its .NET assertion, or <see langword="null"/> when the brace starts a counted repetition of <c>\b</c>
    /// instead, <paramref name="index"/> unmoved.
    /// </returns>
    public static string? ReadSpecial(string pattern, ref int index)
    {
        int nameStart = index + 3;
        int nameEnd = NameEnd(pattern, nameStart);
        if (nameEnd == nameStart && nameStart < pattern.Length)
        {
            return null;
        }

        string assertion = Assertion(pattern, index, nameStart, nameEnd);
        index = nameEnd + 1;
        return assertion;
    }

    /// <summary>The index just past the letters and dashes from <paramref name="nameStart"/>.</summary>
    private static int NameEnd(string pattern, int nameStart)
    {
        int nameEnd = nameStart;
        while (nameEnd < pattern.Length && (char.IsAsciiLetter(pattern[nameEnd]) || pattern[nameEnd] == '-'))
        {
            nameEnd++;
        }

        return nameEnd;
    }

    private static string Assertion(string pattern, int backslash, int nameStart, int nameEnd)
    {
        if (nameEnd == nameStart)
        {
            throw RegexSyntaxException.At("found either the beginning of a special word boundary or a bounded repetition on a \\b with an opening brace, but no closing brace", backslash, nameEnd - backslash);
        }

        if (nameEnd == pattern.Length || pattern[nameEnd] != '}')
        {
            throw RegexSyntaxException.At("special word boundary assertion is either unclosed or contains an invalid character", nameStart - 1, nameEnd - nameStart + 1);
        }

        return Special.TryGetValue(pattern[nameStart..nameEnd], out string? assertion)
            ? assertion
            : throw RegexSyntaxException.At("unrecognized special word boundary assertion, valid choices are: start, end, start-half or end-half", nameStart, nameEnd - nameStart);
    }
}
