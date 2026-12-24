using System.Text.RegularExpressions;
using Snip.Fzf.Terminal.Ansi;

namespace Snip.Fzf.Filter;

/// <summary>Trims coloured text as fzf 0.76.0 does for <c>--ansi</c> with <c>--with-nth</c>. <see cref="FzfAnsiEscapes"/> finds the escape sequences.</summary>
public static class FzfAnsiCodes
{
    /// <summary>
    /// Returns <paramref name="text"/> without its escape sequences or its trailing white space, keeping any trailing
    /// white space a background colour covers, as fzf's <c>transformItem</c> does for the <c>--with-nth</c> fields.
    /// </summary>
    /// <param name="text">The joined <c>--with-nth</c> fields, colour codes included.</param>
    /// <param name="atStart">The colours and attributes set where the text begins.</param>
    /// <returns>The text fzf matches.</returns>
    public static string StripAndTrimEnd(string text, FzfAnsiState atStart)
    {
        string visible = FzfAnsiEscapes.Strip(text);
        return visible[..Math.Max(visible.TrimEnd().Length, BackgroundEnd(text, atStart))];
    }

    // Walks the text's escape sequences, counting the characters between them, and returns where the last character
    // under a background colour ends (fzf's largest background offset).
    private static int BackgroundEnd(string text, FzfAnsiState atStart)
    {
        FzfAnsiState state = atStart;
        int visible = 0;
        int colouredEnd = 0;
        int previousEnd = 0;
        foreach (Match escapeSequence in FzfAnsiEscapes.In(text))
        {
            visible += escapeSequence.Index - previousEnd;
            previousEnd = escapeSequence.Index + escapeSequence.Length;
            colouredEnd = HasBackground(state) ? visible : colouredEnd;
            state = state.After(escapeSequence.Value);
            colouredEnd = HasBackground(state) ? visible : colouredEnd;
        }

        return HasBackground(state) ? visible + text.Length - previousEnd : colouredEnd;
    }

    private static bool HasBackground(FzfAnsiState state) => state.Background != FzfAnsiState.Unset;
}
