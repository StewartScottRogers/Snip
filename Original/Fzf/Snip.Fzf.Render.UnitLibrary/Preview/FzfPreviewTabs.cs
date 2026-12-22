using System.Text;
using Snip.Fzf.Options;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// The columns preview text takes, as fzf 0.76.0's <c>processTabsStr</c>, <c>trimRight</c> and <c>util.StringWidth</c>
/// count them: a tab reaches the next tab stop, a carriage return takes the one column of the <c>␍</c> drawn for it.
/// </summary>
internal static class FzfPreviewTabs
{
    /// <summary>The columns one grapheme takes when it starts in <paramref name="column"/>.</summary>
    public static int WidthAt(string grapheme, int column, int tabstop) => grapheme switch
    {
        "\t" => tabstop - (column % tabstop),
        "\r" => 1,
        _ => FzfDisplayWidth.OfGrapheme(grapheme),
    };

    /// <summary><c>processTabsStr</c>: <paramref name="text"/> with its tabs as spaces, and the column after it when it starts in <paramref name="column"/>.</summary>
    public static (string Text, int EndColumn) Expand(string text, int column, int tabstop)
    {
        StringBuilder expanded = new();
        foreach (string grapheme in FzfDisplayWidth.Graphemes(text))
        {
            int width = WidthAt(grapheme, column, tabstop);
            expanded.Append(grapheme == "\t" ? new string(' ', width) : grapheme);
            column += width;
        }

        return (expanded.ToString(), column);
    }

    /// <summary>
    /// <c>trimRight</c>: the graphemes of <paramref name="text"/> that fit in <paramref name="limit"/> columns, its tab stops
    /// counted from the text's own start, and whether any did not.
    /// </summary>
    public static (string Text, bool IsCut) Cut(string text, int limit, int tabstop)
    {
        int column = 0;
        int length = 0;
        foreach (string grapheme in FzfDisplayWidth.Graphemes(text))
        {
            column += WidthAt(grapheme, column, tabstop);
            if (column > limit)
            {
                return (text[..length], true);
            }

            length += grapheme.Length;
        }

        return (text, false);
    }
}
