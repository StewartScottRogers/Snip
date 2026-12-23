using System.Globalization;
using System.Text;

namespace Snip.Gdu.Options;

/// <summary>Go's <c>%q</c> verb for a string: double quotes, with Go's escapes.</summary>
internal static class GoQuote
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
    public static string Quote(string text)
    {
        StringBuilder quoted = new("\"");
        foreach (Rune rune in text.EnumerateRunes())
        {
            quoted.Append(NamedEscapes.TryGetValue(rune.Value, out string? named) ? named : EscapeOther(rune));
        }

        return quoted.Append('"').ToString();
    }

    /// <summary>Whether Go's <c>strconv.IsPrint</c> holds for <paramref name="rune"/>.</summary>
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
