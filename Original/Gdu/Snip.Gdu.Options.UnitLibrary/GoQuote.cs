using System.Globalization;
using System.Text;

namespace Snip.Gdu.Options;

/// <summary>Go's <c>%q</c> verb for a string: double quotes, with Go's escapes.</summary>
public static class GoQuote
{
    private static readonly Dictionary<int, string> NamedEscapes = new()
    {
        ['"'] = "\\\"",
        ['\\'] = "\\\\",
        ['\a'] = "\\a",
        ['\b'] = "\\b",
        ['\f'] = "\\f",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
        ['\v'] = "\\v",
    };

    // Snip.UnixPaths holds a byte that is not UTF-8 as 0xDC00 plus the byte, a low surrogate without a high one. Go quotes it as \xff.
    private static readonly Dictionary<char, string> ByteOutsideUtf8 =
        Enumerable.Range(0x80, 0x80).ToDictionary(value => (char)(0xDC00 + value), value => string.Create(CultureInfo.InvariantCulture, $"\\x{value:x2}"));

    // Go's strconv.IsPrint is false for these categories (and for every space but U+0020).
    private static readonly HashSet<UnicodeCategory> UnprintableCategories =
    [
        UnicodeCategory.Control,
        UnicodeCategory.Format,
        UnicodeCategory.Surrogate,
        UnicodeCategory.PrivateUse,
        UnicodeCategory.OtherNotAssigned,
        UnicodeCategory.LineSeparator,
        UnicodeCategory.ParagraphSeparator,
        UnicodeCategory.SpaceSeparator,
    ];

    /// <summary>Returns <paramref name="text"/> quoted as Go's <c>strconv.Quote</c> does.</summary>
    /// <param name="text">The text.</param>
    public static string Quote(string text)
    {
        StringBuilder quoted = new("\"");
        int index = 0;
        foreach (Rune rune in text.EnumerateRunes())
        {
            // Half of a surrogate pair reads as U+FFFD.
            quoted.Append(ByteOutsideUtf8.TryGetValue(text[index], out string? escaped) && rune == Rune.ReplacementChar ? escaped : Escape(rune));
            index += rune.Utf16SequenceLength;
        }

        return quoted.Append('"').ToString();
    }

    private static string Escape(Rune rune) => NamedEscapes.TryGetValue(rune.Value, out string? named) ? named : EscapeOther(rune);

    /// <summary>Whether Go's <c>strconv.IsPrint</c> holds for <paramref name="rune"/>.</summary>
    /// <param name="rune">The character.</param>
    public static bool IsPrintable(Rune rune) => rune.Value == ' ' || !UnprintableCategories.Contains(Rune.GetUnicodeCategory(rune));

    private static string EscapeOther(Rune rune)
    {
        if (IsPrintable(rune))
        {
            return rune.ToString();
        }

        string format = rune.Value switch
        {
            < 0x80 => "\\x{0:x2}",
            > 0xffff => "\\U{0:x8}",
            _ => "\\u{0:x4}",
        };
        return string.Format(CultureInfo.InvariantCulture, format, rune.Value);
    }
}
