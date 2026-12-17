using System.Text.RegularExpressions;

namespace Snip.Fzf.Filter;

/// <summary>Removes ANSI escape sequences as fzf 0.76.0's <c>src/ansi.go</c> does for <c>--ansi</c>.</summary>
internal static class FzfAnsiCodes
{
    // CSI and charset selections, OSC strings ended by BEL or ST, any other two-character escape, shift out/in, and a
    // character erased by a backspace.
    private static readonly Regex EscapeSequence = new(
        "\x1b[\\[()][0-9;:?]*[a-zA-Z@]|\x1b\\][0-9]+[;:][\x20-\x7e]*(?:\x1b\\\\|\x07)|\x1b.|[\x0e\x0f]|.\x08",
        RegexOptions.CultureInvariant);

    /// <summary>Returns <paramref name="text"/> without its escape sequences.</summary>
    /// <param name="text">A candidate line.</param>
    /// <returns>The text fzf matches and prints under <c>--ansi</c>.</returns>
    public static string Strip(string text) => EscapeSequence.Replace(text, string.Empty);
}
