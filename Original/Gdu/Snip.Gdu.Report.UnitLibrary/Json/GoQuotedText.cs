using System.Globalization;
using System.Text;

namespace Snip.Gdu.Report.Json;

/// <summary>Quotes text the way gdu's Go error messages do: strconv.Quote for <c>%q</c>, and the single-quoted character of a JSON syntax error.</summary>
public static class GoQuotedText
{
    private const string ShortEscapeCharacters = "\a\b\f\n\r\t\v";

    private const string ShortEscapeLetters = "abfnrtv";

    /// <summary>Quotes text as Go's <c>%q</c> verb does: in double quotes, with backslash, double quote and unprintable characters escaped.</summary>
    /// <param name="text">The text to quote.</param>
    /// <returns>The quoted text.</returns>
    public static string Quote(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder quoted = new("\"");
        foreach (Rune rune in text.EnumerateRunes())
        {
            quoted.Append(rune.Value switch
            {
                '"' => "\\\"",
                '\\' => "\\\\",
                _ => EscapeUnlessPrintable(rune),
            });
        }

        return quoted.Append('"').ToString();
    }

    /// <summary>Quotes one character as Go's JSON syntax errors do: in single quotes, a single quote escaped and a double quote kept.</summary>
    /// <param name="character">The character to quote.</param>
    /// <returns>The quoted character.</returns>
    public static string QuoteCharacter(char character) => character switch
    {
        '\'' => "'\\''",
        '"' => "'\"'",
        '\\' => "'\\\\'",
        _ => "'" + EscapeUnlessPrintable(new Rune(char.IsSurrogate(character) ? '\uFFFD' : character)) + "'",
    };

    private static string EscapeUnlessPrintable(Rune rune)
    {
        if (IsPrintable(rune))
        {
            return rune.ToString();
        }

        int shortEscape = rune.Value < 0x80 ? ShortEscapeCharacters.IndexOf((char)rune.Value, StringComparison.Ordinal) : -1;
        return shortEscape >= 0 ? "\\" + ShortEscapeLetters[shortEscape] : EscapeByValue(rune.Value);
    }

    private static string EscapeByValue(int value) => value switch
    {
        < 0x80 => "\\x" + value.ToString("x2", CultureInfo.InvariantCulture),
        < 0x10000 => "\\u" + value.ToString("x4", CultureInfo.InvariantCulture),
        _ => "\\U" + value.ToString("x8", CultureInfo.InvariantCulture),
    };

    private static bool IsPrintable(Rune rune) => Rune.GetUnicodeCategory(rune) switch
    {
        UnicodeCategory.SpaceSeparator => rune.Value == ' ',
        UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse
            or UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator => false,
        _ => true,
    };
}
