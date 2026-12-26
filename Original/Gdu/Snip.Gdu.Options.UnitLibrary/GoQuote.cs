using System.Globalization;
using System.Text;

namespace Snip.Gdu.Options;

/// <summary>Go's <c>%q</c> verb for a string: double quotes, with Go's escapes.</summary>
internal static class GoQuote
{
    /// <summary>Returns <paramref name="text"/> quoted as Go's <c>strconv.Quote</c> does.</summary>
    public static string Quote(string text)
    {
        StringBuilder quoted = new("\"");
        foreach (Rune rune in text.EnumerateRunes())
        {
            quoted.Append(Escape(rune));
        }

        return quoted.Append('"').ToString();
    }

    private static string Escape(Rune rune) => rune.Value switch
    {
        '"' => "\\\"",
        '\\' => "\\\\",
        '\a' => "\\a",
        '\b' => "\\b",
        '\f' => "\\f",
        '\n' => "\\n",
        '\r' => "\\r",
        '\t' => "\\t",
        '\v' => "\\v",
        _ => EscapeOther(rune),
    };

    private static string EscapeOther(Rune rune)
    {
        if (rune.Value < 0x80)
        {
            return rune.Value < 0x20 || rune.Value == 0x7f
                ? string.Create(CultureInfo.InvariantCulture, $"\\x{rune.Value:x2}")
                : rune.ToString();
        }

        UnicodeCategory category = Rune.GetUnicodeCategory(rune);
        bool printable = category is not (UnicodeCategory.Control or UnicodeCategory.Format
            or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned
            or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator or UnicodeCategory.SpaceSeparator);
        if (printable)
        {
            return rune.ToString();
        }

        return rune.Value > 0xffff
            ? string.Create(CultureInfo.InvariantCulture, $"\\U{rune.Value:x8}")
            : string.Create(CultureInfo.InvariantCulture, $"\\u{rune.Value:x4}");
    }
}
