using System.Globalization;
using System.Text;

namespace Snip.Miller.Dsl.Parser;

/// <summary>Quotes text as Go's <c>%q</c> verb does, which mlr uses for the token text in a parse or lexer error.</summary>
internal static class GoStringQuoting
{
    private static readonly Dictionary<int, string> NamedEscapes = new()
    {
        ['\\'] = "\\\\",
        ['\a'] = "\\a",
        ['\b'] = "\\b",
        ['\f'] = "\\f",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
        ['\v'] = "\\v",
    };

    /// <summary>Wraps <paramref name="text"/> in double quotes, escaping double quotes, backslashes and characters Go does not print.</summary>
    /// <param name="text">The text to quote.</param>
    /// <returns>The quoted text, as Go's <c>%q</c> gives a string.</returns>
    public static string Quote(string text) => QuoteWith('"', text);

    /// <summary>Wraps <paramref name="character"/> in single quotes, escaping a single quote, a backslash and a character Go does not print.</summary>
    /// <param name="character">The character to quote.</param>
    /// <returns>The quoted character, as Go's <c>%q</c> gives a rune.</returns>
    public static string QuoteCharacter(string character) => QuoteWith('\'', character);

    private static string QuoteWith(char delimiter, string text)
    {
        StringBuilder quoted = new();
        quoted.Append(delimiter);
        foreach (Rune rune in text.EnumerateRunes())
        {
            quoted.Append(Escape(rune, delimiter));
        }

        return quoted.Append(delimiter).ToString();
    }

    private static string Escape(Rune rune, char delimiter)
    {
        if (rune.Value == delimiter)
        {
            return "\\" + delimiter;
        }

        if (NamedEscapes.TryGetValue(rune.Value, out string? escape))
        {
            return escape;
        }

        return IsPrintable(rune) ? rune.ToString() : EscapeByNumber(rune.Value);
    }

    private static string EscapeByNumber(int code) => code switch
    {
        < 0x80 => "\\x" + code.ToString("x2", CultureInfo.InvariantCulture),
        < 0x10000 => "\\u" + code.ToString("x4", CultureInfo.InvariantCulture),
        _ => "\\U" + code.ToString("x8", CultureInfo.InvariantCulture),
    };

    /// <summary>Whether Go prints the character as it is: letters, marks, numbers, punctuation, symbols and the ASCII space.</summary>
    /// <remarks>The categories are .NET's, so a character added after Go's Unicode 15 is shown as it is where mlr escapes it.</remarks>
    private static bool IsPrintable(Rune rune) => rune.Value == ' ' || Rune.GetUnicodeCategory(rune) is not (
        UnicodeCategory.SpaceSeparator or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator or
        UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned);
}
