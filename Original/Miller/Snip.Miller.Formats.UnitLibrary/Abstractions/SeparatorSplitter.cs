using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>Splits a record's text into fields, or a field into its name and value, at a literal separator or a regular expression.</summary>
internal sealed class SeparatorSplitter
{
    private readonly string separator;
    private readonly Regex? regex;
    private readonly bool allowRepeat;

    private SeparatorSplitter(string separator, Regex? regex, bool allowRepeat)
    {
        this.separator = separator;
        this.regex = regex;
        this.allowRepeat = allowRepeat;
    }

    /// <summary>Makes a splitter at a literal separator.</summary>
    /// <param name="separator">The separator; empty splits between every character, as Go does.</param>
    /// <param name="allowRepeat">Whether runs of the separator count as one, so no piece is empty.</param>
    /// <returns>The splitter.</returns>
    public static SeparatorSplitter AtText(string separator, bool allowRepeat) => new(separator, null, allowRepeat);

    /// <summary>Makes a splitter at the matches of a regular expression.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The splitter.</returns>
    /// <exception cref="MillerFormatException">The pattern does not parse.</exception>
    public static SeparatorSplitter AtRegex(string pattern) => new(string.Empty, SeparatorRegex.Compile(pattern), allowRepeat: false);

    /// <summary>Splits text into all its pieces.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The pieces, in order.</returns>
    public List<string> Split(string text)
    {
        if (this.regex is not null)
        {
            return SeparatorRegex.Split(this.regex, text, -1);
        }

        List<string> pieces = this.separator.Length == 0 ? SplitCharacters(text) : [.. text.Split(this.separator)];
        if (this.allowRepeat)
        {
            pieces.RemoveAll(piece => piece.Length == 0);
        }

        return pieces;
    }

    /// <summary>Splits a field at its first separator into a name and a value.</summary>
    /// <param name="field">The field.</param>
    /// <param name="name">The text before the separator.</param>
    /// <param name="value">The text after it.</param>
    /// <returns><see langword="false"/> when the field holds no separator.</returns>
    public bool TrySplitPair(string field, out string name, out string value)
    {
        List<string> pieces = this.regex is not null ? SeparatorRegex.Split(this.regex, field, 2) : SplitPairAtText(field, this.separator);
        bool split = pieces.Count == 2;
        name = split ? pieces[0] : string.Empty;
        value = split ? pieces[1] : string.Empty;
        return split;
    }

    /// <summary>Splits at the first literal separator, as Go's <c>strings.SplitN(text, separator, 2)</c> does.</summary>
    private static List<string> SplitPairAtText(string text, string separator)
    {
        if (separator.Length > 0)
        {
            return [.. text.Split(separator, 2)];
        }

        List<string> characters = SplitCharacters(text);
        return characters.Count < 2 ? characters : [characters[0], text[characters[0].Length..]];
    }

    /// <summary>Splits text into its characters (Unicode scalar values), as Go's split at an empty separator does.</summary>
    private static List<string> SplitCharacters(string text)
    {
        List<string> characters = [];
        foreach (Rune rune in text.EnumerateRunes())
        {
            characters.Add(rune.ToString());
        }

        return characters;
    }
}
