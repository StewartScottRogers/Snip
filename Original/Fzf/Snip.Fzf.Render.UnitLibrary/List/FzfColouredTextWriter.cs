using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

/// <summary>fzf 0.76.0's <c>printColoredString</c> and <c>processTabs</c> (<c>src/terminal.go</c>, MIT): text with styled stretches, its tabs expanded.</summary>
internal static class FzfColouredTextWriter
{
    /// <summary>Writes <paramref name="text"/>, each styled stretch in its own style and the rest in <paramref name="baseStyle"/>.</summary>
    /// <param name="writer">The row's writer.</param>
    /// <param name="text">The fitted text.</param>
    /// <param name="baseStyle">The style outside the stretches.</param>
    /// <param name="tabstop">The columns between tab stops.</param>
    /// <param name="tabColumn">The columns drawn before the text that its tabs count.</param>
    public static void Write(FzfRowWriter writer, FzfFittedText text, CellStyle baseStyle, int tabstop, int tabColumn = 0)
    {
        Rune[] runes = text.Runes;
        int index = 0;
        int column = tabColumn;
        foreach (FzfColourOffset offset in text.Offsets)
        {
            int begin = Math.Clamp(offset.Start, index, runes.Length);
            int end = Math.Clamp(offset.End, begin, runes.Length);
            column = WriteRunes(writer, runes[index..begin], baseStyle, column, tabstop);
            column = WriteRunes(writer, runes[begin..end], offset.Style, column, tabstop);
            index = end;
        }

        WriteRunes(writer, runes[index..], baseStyle, column, tabstop);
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
