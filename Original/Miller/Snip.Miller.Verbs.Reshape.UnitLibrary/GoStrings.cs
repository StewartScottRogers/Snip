using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>Go's <c>strings.Split</c> and <c>strings.SplitN(s, sep, 2)</c>, which split on every code point when the separator is empty.</summary>
internal static class GoStrings
{
    /// <summary>Splits as Go's <c>strings.Split</c> does: an empty separator splits after each code point (and the empty string into nothing).</summary>
    /// <param name="text">The text.</param>
    /// <param name="separator">The separator.</param>
    /// <returns>The pieces.</returns>
    public static string[] Split(string text, string separator) =>
        separator.Length == 0 ? [.. MillerTextEncoding.Characters(text)] : text.Split(separator);

    /// <summary>Splits as Go's <c>lib.SplitString</c> does: the empty string gives no pieces.</summary>
    /// <param name="text">The text.</param>
    /// <param name="separator">The separator.</param>
    /// <returns>The pieces.</returns>
    public static string[] SplitNonEmpty(string text, string separator) => text.Length == 0 ? [] : Split(text, separator);

    /// <summary>Splits at the first separator as Go's <c>strings.SplitN(text, separator, 2)</c> does.</summary>
    /// <param name="text">The text.</param>
    /// <param name="separator">The separator.</param>
    /// <returns>The text before and after the separator, or <see langword="null"/> when there is no pair.</returns>
    public static (string Key, string Value)? SplitPair(string text, string separator)
    {
        if (separator.Length == 0)
        {
            string[] characters = [.. MillerTextEncoding.Characters(text)];
            return characters.Length < 2 ? null : (characters[0], text[characters[0].Length..]);
        }

        int at = text.IndexOf(separator, StringComparison.Ordinal);
        return at < 0 ? null : (text[..at], text[(at + separator.Length)..]);
    }
}
