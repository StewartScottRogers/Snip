using System.Globalization;
using System.Text;

namespace Snip.Miller.Verbs.Values;

/// <summary>Quotes a string as Go's <c>strconv</c> does for <c>%q</c> and <c>%#v</c>.</summary>
internal static class GoQuotedText
{
    private const string NamedCharacters = "\a\b\f\n\r\t\v\\\"";
    private const string Names = "abfnrtv\\\"";

    /// <summary>Quotes with double quotes, escaping what does not print, as <c>strconv.Quote</c> does.</summary>
    /// <param name="value">The string.</param>
    /// <param name="asciiOnly">Whether to escape everything outside ASCII, as <c>strconv.QuoteToASCII</c> does.</param>
    /// <returns>The quoted string.</returns>
    public static string Quote(string value, bool asciiOnly)
    {
        StringBuilder quoted = new("\"");
        foreach (string character in MillerTextEncoding.Characters(value))
        {
            quoted.Append(MillerTextEncoding.IsLoneByte(character[0]) ? $"\\x{(byte)character[0]:x2}" : Escape(Rune.GetRuneAt(character, 0), asciiOnly));
        }

        return quoted.Append('"').ToString();
    }

    /// <summary>Tells whether a string can stand between backquotes unchanged, as <c>strconv.CanBackquote</c> does.</summary>
    /// <param name="value">The string.</param>
    /// <returns><see langword="false"/> when it holds a backquote, a control character other than a tab, or a byte order mark.</returns>
    public static bool CanBackquote(string value) => !value.Any(character => character is (< ' ' and not '\t') or '`' or '\u007f' or '\ufeff');

    private static string Escape(Rune rune, bool asciiOnly)
    {
        int named = rune.IsAscii ? NamedCharacters.IndexOf((char)rune.Value, StringComparison.Ordinal) : -1;
        if (named >= 0)
        {
            return "\\" + Names[named];
        }

        if (IsPrintable(rune) && (rune.IsAscii || !asciiOnly))
        {
            return rune.ToString();
        }

        return EscapeByNumber(rune);
    }

    private static string EscapeByNumber(Rune rune)
    {
        if (rune.IsAscii)
        {
            return "\\x" + rune.Value.ToString("x2", CultureInfo.InvariantCulture);
        }

        return rune.IsBmp
            ? "\\u" + rune.Value.ToString("x4", CultureInfo.InvariantCulture)
            : "\\U" + rune.Value.ToString("x8", CultureInfo.InvariantCulture);
    }

    /// <summary>Go's <c>unicode.IsPrint</c>: letters, marks, numbers, punctuation, symbols and the ASCII space.</summary>
    private static bool IsPrintable(Rune rune) => rune.Value == ' ' || Rune.GetUnicodeCategory(rune) is not (
        UnicodeCategory.SpaceSeparator or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator or
        UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned);
}
