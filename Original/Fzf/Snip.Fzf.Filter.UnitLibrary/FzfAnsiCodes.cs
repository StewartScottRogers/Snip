using System.Text.RegularExpressions;

namespace Snip.Fzf.Filter;

/// <summary>Removes ANSI escape sequences as fzf 0.76.0's <c>src/ansi.go</c> does for <c>--ansi</c>.</summary>
public static class FzfAnsiCodes
{
    // One character but a line feed, both halves of it when UTF-16 needs two.
    private const string AnyCharacter = "(?:[\ud800-\udbff][\udc00-\udfff]|.)";

    // CSI and charset selections, OSC strings ended by BEL or ST, any other two-character escape, shift out/in, and a
    // character erased by a backspace.
    private static readonly Regex EscapeSequence = new(
        "\x1b[\\[()][0-9;:?]*[a-zA-Z@]|\x1b\\][0-9]+[;:][\x20-\x7e]*(?:\x1b\\\\|\x07)|\x1b" + AnyCharacter + "|[\x0e\x0f]|" + AnyCharacter + "\x08",
        RegexOptions.CultureInvariant);

    /// <summary>Returns <paramref name="text"/> without its escape sequences.</summary>
    /// <param name="text">A candidate line.</param>
    /// <returns>The text fzf matches and prints under <c>--ansi</c>.</returns>
    public static string Strip(string text) => EscapeSequence.Replace(text, string.Empty);

    /// <summary>
    /// Returns <paramref name="text"/> without its escape sequences or its trailing white space, keeping any trailing
    /// white space a background colour covers, as fzf's <c>transformItem</c> does for the <c>--with-nth</c> fields.
    /// </summary>
    /// <param name="text">The joined <c>--with-nth</c> fields, colour codes included.</param>
    /// <returns>The text fzf matches.</returns>
    public static string StripAndTrimEnd(string text)
    {
        string visible = Strip(text);
        return visible[..Math.Max(visible.TrimEnd().Length, BackgroundScan(text, backgroundAtStart: false).ColouredEnd)];
    }

    /// <summary>Returns whether a background colour is set at the end of <paramref name="text"/>.</summary>
    /// <param name="text">Text with colour codes.</param>
    /// <param name="backgroundAtStart">Whether a background colour is set where the text begins.</param>
    /// <returns>Whether a background colour is still set after the text.</returns>
    public static bool BackgroundAtEnd(string text, bool backgroundAtStart) => BackgroundScan(text, backgroundAtStart).BackgroundAtEnd;

    // Walks the text's escape sequences, counting the characters between them, and returns where the last character
    // under a background colour ends (fzf's largest background offset) and whether a background colour is set at the end.
    private static (int ColouredEnd, bool BackgroundAtEnd) BackgroundScan(string text, bool backgroundAtStart)
    {
        bool background = backgroundAtStart;
        int visible = 0;
        int colouredEnd = 0;
        int previousEnd = 0;
        foreach (Match escapeSequence in EscapeSequence.Matches(text))
        {
            visible += escapeSequence.Index - previousEnd;
            previousEnd = escapeSequence.Index + escapeSequence.Length;
            colouredEnd = background ? visible : colouredEnd;
            background = FzfSgrBackground.After(escapeSequence.Value, background);
            colouredEnd = background ? visible : colouredEnd;
        }

        visible += text.Length - previousEnd;
        return (background ? visible : colouredEnd, background);
    }
}
