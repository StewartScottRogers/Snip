using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>Draws the bordered box tview puts around a page.</summary>
internal static class BoxFrame
{
    private const string SingleBorder = "─│┌┐└┘";
    private const string DoubleBorder = "═║╔╗╚╝";

    /// <summary>Clears an area and draws a border around it.</summary>
    /// <param name="screen">The frame.</param>
    /// <param name="area">The box, border included.</param>
    /// <param name="border">The border's style.</param>
    /// <param name="inside">The style of the cells inside.</param>
    /// <param name="hasFocus">Whether keys go to the box, which gives it a double border.</param>
    public static void Draw(ScreenBuffer screen, ScreenArea area, CellStyle border, CellStyle inside, bool hasFocus)
    {
        string characters = hasFocus ? DoubleBorder : SingleBorder;
        ScreenCell Border(int index) => new(characters[index].ToString(), 1, border);
        int bottom = area.Row + area.Rows - 1;
        int right = area.Column + area.Columns - 1;
        screen.Fill(area, Border(0));
        screen.Fill(new ScreenArea(area.Row + 1, area.Column, area.Rows - 2, area.Columns), Border(1));
        screen.Fill(area.Inside(1), ScreenCell.Space(inside));
        screen.Fill(new ScreenArea(area.Row, area.Column, 1, 1), Border(2));
        screen.Fill(new ScreenArea(area.Row, right, 1, 1), Border(3));
        screen.Fill(new ScreenArea(bottom, area.Column, 1, 1), Border(4));
        screen.Fill(new ScreenArea(bottom, right, 1, 1), Border(5));
    }

    /// <summary>Writes a title in the middle of a box's top border.</summary>
    /// <param name="screen">The frame.</param>
    /// <param name="area">The box, border included.</param>
    /// <param name="title">The title.</param>
    /// <param name="style">Its style.</param>
    public static void DrawTitle(ScreenBuffer screen, ScreenArea area, string title, CellStyle style)
    {
        StyledText text = new StyledText().Append(title, style);
        int width = area.Columns - 2;
        int indent = Math.Max(0, (width / 2) - (text.Width / 2));
        screen.Put(area.Row, area.Column + 1 + indent, text, width - indent);
    }
}
