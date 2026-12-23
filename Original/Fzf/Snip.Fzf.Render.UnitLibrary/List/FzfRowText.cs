using System.Globalization;
using System.Text;
using Snip.Fzf.Options;

namespace Snip.Fzf.Render.List;

/// <summary>
/// The widths and cuts of a line's text, as fzf 0.76.0 measures them (<c>util.RunesWidth</c>, <c>util.Truncate</c> and
/// <c>Terminal.trimRight</c> in <c>src/</c>, MIT): grapheme by grapheme, a tab reaching the next tab stop.
/// </summary>
internal static class FzfRowText
{
    /// <summary>The grapheme clusters of <paramref name="text"/>, in order.</summary>
    public static IEnumerable<string> GraphemesOf(string text)
    {
        TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(text);
        while (elements.MoveNext())
        {
            yield return elements.GetTextElement();
        }
    }

    /// <summary>The grapheme clusters of <paramref name="runes"/>, each with its rune count.</summary>
    public static IEnumerable<(string Text, int Runes)> GraphemesOf(IEnumerable<Rune> runes) =>
        GraphemesOf(string.Concat(runes)).Select(grapheme => (grapheme, grapheme.EnumerateRunes().Count()));

    /// <summary>The columns one grapheme takes (a control character takes none).</summary>
    public static int WidthOf(string grapheme) => FzfDisplayWidth.Of(grapheme);

    /// <summary>The columns a grapheme takes after <paramref name="column"/> columns: a tab reaches the next tab stop.</summary>
    public static int WidthAt(string grapheme, int column, int tabstop) =>
        grapheme == "\t" ? tabstop - (column % tabstop) : WidthOf(grapheme);

    /// <summary>
    /// <c>util.RunesWidth</c>: the columns <paramref name="runes"/> take after <paramref name="prefixWidth"/> columns, stopping
    /// at the first grapheme that takes them past <paramref name="limit"/>, whose rune index it gives (-1 when none does).
    /// </summary>
    public static (int Width, int OverflowIndex) Measure(IReadOnlyList<Rune> runes, int prefixWidth, int tabstop, int limit)
    {
        int width = 0;
        int index = 0;
        foreach ((string text, int count) in GraphemesOf(runes))
        {
            width += WidthAt(text, prefixWidth + width, tabstop);
            if (width > limit)
            {
                return (width, index);
            }

            index += count;
        }

        return (width, -1);
    }

    /// <summary>
    /// The runes of <paramref name="text"/> from <paramref name="start"/> on that fit in <paramref name="limit"/> columns, or -1
    /// when all of them do. It reads no further than that, so cutting a long text piece by piece costs time in line with its length.
    /// </summary>
    public static int OverflowIndex(string text, int start, int tabstop, int limit)
    {
        int width = 0;
        int runes = 0;
        while (start < text.Length)
        {
            string grapheme = StringInfo.GetNextTextElement(text, start);
            width += WidthAt(grapheme, width, tabstop);
            if (width > limit)
            {
                return runes;
            }

            runes += grapheme.EnumerateRunes().Count();
            start += grapheme.Length;
        }

        return -1;
    }

    /// <summary><c>displayWidthWithLimit</c>: the columns <paramref name="runes"/> take, counted until they pass <paramref name="limit"/>.</summary>
    public static int WidthWithLimit(IReadOnlyList<Rune> runes, int tabstop, int limit) => Measure(runes, 0, tabstop, limit).Width;

    /// <summary><c>overflow</c>: whether <paramref name="runes"/> take more than <paramref name="limit"/> columns.</summary>
    public static bool Overflows(IReadOnlyList<Rune> runes, int tabstop, int limit) => WidthWithLimit(runes, tabstop, limit) > limit;

    /// <summary><c>trimRight</c>: the runes that fit in <paramref name="width"/> columns from the left, all of them when the text is no wider.</summary>
    public static Rune[] TrimRight(Rune[] runes, int tabstop, int width)
    {
        int overflow = Measure(runes, 0, tabstop, width).OverflowIndex;
        return overflow < 0 ? runes : runes[..overflow];
    }

    /// <summary><c>util.Truncate</c>: the whole graphemes of <paramref name="text"/> that fit in <paramref name="limit"/> columns, and their width.</summary>
    public static (Rune[] Runes, int Width) Truncate(string text, int limit)
    {
        List<Rune> runes = [];
        int width = 0;
        foreach (string grapheme in GraphemesOf(text))
        {
            int graphemeWidth = WidthOf(grapheme);
            if (width + graphemeWidth > limit)
            {
                break;
            }

            width += graphemeWidth;
            runes.AddRange(grapheme.EnumerateRunes());
        }

        return ([.. runes], width);
    }
}
