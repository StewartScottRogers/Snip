using System.Text.RegularExpressions;
using Snip.Fzf.Options;
using Snip.Fzf.Terminal.Ansi;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// fzf 0.76.0's <c>wordWrapAnsiLine</c>: splits a line at the spaces and tabs that let its words fit the preview's width,
/// dropping the one it splits at and keeping the escape sequences. A word wider than the preview is left whole, for
/// <see cref="FzfPreviewTextWindow"/> to wrap.
/// </summary>
internal sealed class FzfPreviewWordWrap
{
    private readonly string line;
    private readonly int width;
    private readonly int signWidth;
    private readonly int tabstop;
    private readonly List<string> parts = [];
    private int available;
    private int partStart;
    private int partWidth;
    private (int Start, int End, int WidthAfter) lastSpace;

    private FzfPreviewWordWrap(string line, int width, int signWidth, int tabstop)
    {
        this.line = line;
        this.width = width;
        this.signWidth = signWidth;
        this.tabstop = tabstop;
        available = width;
    }

    /// <summary>The parts of <paramref name="line"/>, each drawn from its own row; those after the first follow a wrap sign.</summary>
    /// <param name="line">The line, with its escape sequences.</param>
    /// <param name="width">The preview's columns, at least one.</param>
    /// <param name="signWidth">The wrap sign's columns.</param>
    /// <param name="tabstop">The columns between tab stops.</param>
    public static IReadOnlyList<string> Split(string line, int width, int signWidth, int tabstop) =>
        new FzfPreviewWordWrap(line, width, signWidth, tabstop).Split();

    private List<string> Split()
    {
        int position = 0;
        foreach (Match escape in FzfAnsiEscapes.In(line))
        {
            TakeText(position, escape.Index);
            position = escape.Index + escape.Length;
        }

        TakeText(position, line.Length);
        parts.Add(line[partStart..]);
        return parts;
    }

    private void TakeText(int start, int end)
    {
        foreach (string grapheme in FzfDisplayWidth.Graphemes(line[start..end]))
        {
            partWidth += WidthOf(grapheme);
            if (IsSpace(grapheme))
            {
                lastSpace = (start, start + 1, partWidth);
            }

            if (partWidth > available && lastSpace.End > partStart)
            {
                EndPartAtLastSpace();
            }

            start += grapheme.Length;
        }
    }

    private static bool IsSpace(string grapheme) => grapheme is " " or "\t";

    /// <summary>The columns a grapheme takes next in the part; a carriage return takes none here, unlike where it is drawn.</summary>
    private int WidthOf(string grapheme) => grapheme == "\t" ? tabstop - (partWidth % tabstop) : FzfDisplayWidth.OfGrapheme(grapheme);

    private void EndPartAtLastSpace()
    {
        parts.Add(line[partStart..lastSpace.Start]);
        partStart = lastSpace.End;
        partWidth -= lastSpace.WidthAfter;
        available = width - signWidth;
    }
}
