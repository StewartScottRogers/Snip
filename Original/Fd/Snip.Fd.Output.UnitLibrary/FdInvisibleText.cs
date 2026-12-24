using System.Globalization;
using System.Text;

namespace Snip.Fd.Output;

/// <summary>
/// Writes characters that would act on a terminal, or not show on it, as text: fd does so in every error, and in
/// results printed at a terminal.
/// </summary>
public static class FdInvisibleText
{
    // The invisible characters fd escapes besides the control characters, first and last of each run.
    private static readonly (int First, int Last)[] EscapedRuns =
    [
        (0x00AD, 0x00AD), (0x180E, 0x180E), (0x200B, 0x200F), (0x202A, 0x202E), (0x2060, 0x206F),
        (0xFEFF, 0xFEFF), (0xFFF9, 0xFFFB), (0xE0000, 0xE007F),
    ];

    /// <summary>Writes each control or invisible character but a tab as <c>\x1B</c> or <c>\u{202E}</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with those characters escaped.</returns>
    public static string Escape(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder escaped = new();
        foreach (Rune character in text.EnumerateRunes())
        {
            _ = escaped.Append(IsEscaped(character) ? EscapeCode(character.Value) : character.ToString());
        }

        return escaped.ToString();
    }

    private static bool IsEscaped(Rune character) =>
        character.Value != '\t'
        && (Rune.IsControl(character) || EscapedRuns.Any(run => character.Value >= run.First && character.Value <= run.Last));

    private static string EscapeCode(int value) => value <= 0xFF
        ? string.Create(CultureInfo.InvariantCulture, $"\\x{value:X2}")
        : string.Create(CultureInfo.InvariantCulture, $"\\u{{{value:X4}}}");
}
