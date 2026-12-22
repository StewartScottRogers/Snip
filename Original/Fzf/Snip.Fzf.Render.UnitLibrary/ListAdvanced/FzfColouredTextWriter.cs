using System.Text;
using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>fzf 0.76.0's <c>printColoredString</c> and <c>processTabs</c> (<c>src/terminal.go</c>, MIT): text with styled stretches, its tabs expanded.</summary>
internal static class FzfColouredTextWriter
{
    /// <summary>Writes <paramref name="part"/>, each styled stretch in its own style and the rest in <paramref name="baseStyle"/>.</summary>
    public static void Write(FzfRowWriter writer, FzfLinePart part, CellStyle baseStyle, int tabstop)
    {
        Rune[] text = part.Text.Runes;
        int index = 0;
        int column = part.TabColumn;
        foreach (FzfColourOffset offset in part.Text.Offsets)
        {
            int begin = Math.Clamp(offset.Start, index, text.Length);
            int end = Math.Clamp(offset.End, begin, text.Length);
            column = WriteRunes(writer, text[index..begin], baseStyle, column, tabstop);
            column = WriteRunes(writer, text[begin..end], offset.Style, column, tabstop);
            index = end;
        }

        WriteRunes(writer, text[index..], baseStyle, column, tabstop);
    }

    private static int WriteRunes(FzfRowWriter writer, Rune[] runes, CellStyle style, int column, int tabstop)
    {
        foreach ((string grapheme, _) in FzfRowText.GraphemesOf(runes))
        {
            int width = FzfRowText.WidthAt(grapheme, column, tabstop);
            if (grapheme == "\t")
            {
                writer.Write(new string(' ', width), style);
            }
            else
            {
                writer.WriteGrapheme(grapheme, width, style);
            }

            column += width;
        }

        return column;
    }
}
