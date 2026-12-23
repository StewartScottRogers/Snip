using System.Globalization;
using System.Text;

namespace Snip.Eza.Metadata;

/// <summary>
/// Quotes text as eza 0.23.5 quotes paths in its error messages and extended attribute values, as measured: in double
/// quotes, with <c>\"</c>, <c>\\</c>, <c>\n</c>, <c>\r</c>, <c>\t</c> and <c>\0</c> escaped, and any other character that
/// does not print by itself (control, format, private use, unassigned, a space other than the plain one, a combining
/// mark) written as its code point: <c>\u{1b}</c>, <c>\u{301}</c>.
/// </summary>
public static class RustDebugText
{
    private static readonly Dictionary<int, string> Escapes = new()
    {
        ['\\'] = "\\\\",
        ['"'] = "\\\"",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
        ['\0'] = "\\0",
    };

    private static readonly HashSet<UnicodeCategory> CategoriesWrittenAsCodePoints =
    [
        UnicodeCategory.Control,
        UnicodeCategory.Format,
        UnicodeCategory.Surrogate,
        UnicodeCategory.PrivateUse,
        UnicodeCategory.OtherNotAssigned,
        UnicodeCategory.LineSeparator,
        UnicodeCategory.ParagraphSeparator,
        UnicodeCategory.SpaceSeparator,
        UnicodeCategory.NonSpacingMark,
        UnicodeCategory.EnclosingMark,
    ];

    /// <summary>Quotes the text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The quoted text.</returns>
    public static string Quote(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder quoted = new("\"");
        foreach (Rune rune in text.EnumerateRunes())
        {
            quoted.Append(Escape(rune));
        }

        return quoted.Append('"').ToString();
    }

    private static string Escape(Rune rune)
    {
        if (Escapes.TryGetValue(rune.Value, out string? escape))
        {
            return escape;
        }

        return rune.Value != ' ' && CategoriesWrittenAsCodePoints.Contains(Rune.GetUnicodeCategory(rune))
            ? "\\u{" + rune.Value.ToString("x", CultureInfo.InvariantCulture) + "}"
            : rune.ToString();
    }
}
