using System.Collections.Frozen;
using System.Globalization;
using System.Text;

namespace Snip.Bat.Cache;

/// <summary>Text as Rust's <c>{:?}</c> prints it.</summary>
internal static class RustDebugText
{
    private static readonly FrozenDictionary<int, string> NamedEscapes = new Dictionary<int, string>
    {
        ['\\'] = @"\\",
        ['"'] = "\\\"",
        ['\t'] = @"\t",
        ['\r'] = @"\r",
        ['\n'] = @"\n",
        ['\0'] = @"\0",
    }.ToFrozenDictionary();

    private static readonly FrozenSet<UnicodeCategory> EscapedCategories = new[]
    {
        UnicodeCategory.Control,
        UnicodeCategory.Format,
        UnicodeCategory.PrivateUse,
        UnicodeCategory.OtherNotAssigned,
        UnicodeCategory.LineSeparator,
        UnicodeCategory.ParagraphSeparator,
        UnicodeCategory.SpaceSeparator,
        UnicodeCategory.NonSpacingMark,
        UnicodeCategory.EnclosingMark,
    }.ToFrozenSet();

    /// <summary>Puts a text in double quotes, with what Rust escapes escaped: backslashes, quotes, and characters that do not
    /// print or that combine with the one before them.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The quoted text.</returns>
    public static string Quote(string text) => $"\"{string.Concat(text.EnumerateRunes().Select(Escape))}\"";

    private static string Escape(Rune rune)
    {
        if (NamedEscapes.TryGetValue(rune.Value, out string? escape))
        {
            return escape;
        }

        return rune.Value == ' ' || !EscapedCategories.Contains(Rune.GetUnicodeCategory(rune))
            ? rune.ToString()
            : string.Create(CultureInfo.InvariantCulture, $"\\u{{{rune.Value:x}}}");
    }
}
