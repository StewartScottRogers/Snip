using System.Text;
using Snip.Fzf.Options;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>Text with tabs on the screen, as fzf 0.76.0's <c>processTabsStr</c> lays it out: a tab runs to the next tab stop.</summary>
internal static class FzfTabbedText
{
    /// <summary>Replaces the tabs of text starting at column <paramref name="start"/> by the spaces they show as.</summary>
    public static string Expand(string text, int start, int tabstop)
    {
        StringBuilder expanded = new();
        int column = start;
        foreach (string grapheme in FzfDisplayWidth.Graphemes(text))
        {
            int width = WidthAt(grapheme, column, tabstop);
            expanded.Append(grapheme == "\t" ? new string(' ', width) : grapheme);
            column += width;
        }

        return expanded.ToString();
    }

    /// <summary>The columns text starting at column <paramref name="start"/> takes.</summary>
    public static int Width(string text, int start, int tabstop) =>
        FzfDisplayWidth.Graphemes(text).Aggregate(start, (column, grapheme) => column + WidthAt(grapheme, column, tabstop)) - start;

    private static int WidthAt(string grapheme, int column, int tabstop) =>
        grapheme == "\t" ? tabstop - (column % tabstop) : FzfDisplayWidth.OfGrapheme(grapheme);
}
