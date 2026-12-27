using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>Writes text as Rust's <c>{:?}</c> does, in ripgrep's messages.</summary>
public static class RustDebugText
{
    private static readonly Dictionary<int, string> SimpleEscapes = new()
    {
        ['\\'] = "\\\\",
        ['"'] = "\\\"",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
        ['\0'] = "\\0",
    };

    // Rust escapes what it does not count as printable, and marks that would join the character before them.
    private static readonly HashSet<UnicodeCategory> EscapedCategories =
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

    /// <summary>Quotes a string.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text in double quotes, with backslashes, quotes and characters that do not show by themselves escaped.</returns>
    public static string Quote(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder quoted = new("\"");
        for (int index = 0; index < text.Length; index += char.IsSurrogatePair(text, index) ? 2 : 1)
        {
            Append(quoted, char.IsSurrogatePair(text, index) ? char.ConvertToUtf32(text, index) : text[index]);
        }

        return quoted.Append('"').ToString();
    }

    /// <summary>Writes a list of strings.</summary>
    /// <param name="texts">The strings.</param>
    /// <returns>The strings quoted, separated by commas and in square brackets.</returns>
    public static string QuoteList(IEnumerable<string> texts) => $"[{string.Join(", ", texts.Select(Quote))}]";

    // Off Windows such a half is a byte of a name that is not UTF-8, as PathBytes holds it, and Rust shows the byte.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static string? ByteEscapeOf(int character) =>
        !OperatingSystem.IsWindows() && character is >= 0xDC80 and <= 0xDCFF ? "\\x" + (character & 0xFF).ToString("X2", CultureInfo.InvariantCulture) : null;

    private static void Append(StringBuilder quoted, int character)
    {
        string? escaped = SimpleEscapes.GetValueOrDefault(character) ?? ByteEscapeOf(character);
        if (escaped is not null)
        {
            quoted.Append(escaped);
        }
        else if (character != ' ' && EscapedCategories.Contains(CharUnicodeInfo.GetUnicodeCategory(character)))
        {
            quoted.Append("\\u{").Append(character.ToString("x", CultureInfo.InvariantCulture)).Append('}');
        }
        else
        {
            quoted.Append(char.ConvertFromUtf32(character));
        }
    }
}
