using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>A titled box of text in the middle of the screen that the movement keys scroll, as tview's <c>TextView</c>.</summary>
/// <param name="theme">The colours.</param>
/// <param name="title">The title on the border.</param>
/// <param name="lines">The text.</param>
internal sealed class ScrollBox(TuiTheme theme, string title, IReadOnlyList<StyledText> lines) : IPage
{
    private const int BoxWidth = 80;

    private int offset;
    private int pageRows;
    private int lastOffset;

    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen)
    {
        // A border, and two columns and rows of space inside it.
        List<StyledText> wrapped = [.. lines.SelectMany(line => line.Wrap(BoxWidth - 6))];
        int height = Math.Min(screen.Rows, wrapped.Count + 6);
        ScreenArea area = new((screen.Rows - height) / 2, (screen.Columns - BoxWidth) / 2, height, BoxWidth);
        BoxFrame.Draw(screen, area, theme.Box, theme.Box, hasFocus: true);
        BoxFrame.DrawTitle(screen, area, title, theme.BoxTitle);
        ScreenArea inside = area.Inside(3);
        pageRows = Math.Max(0, inside.Rows);
        lastOffset = wrapped.Count - pageRows;
        offset = Math.Clamp(offset, 0, lastOffset);
        for (int row = 0; row < pageRows; row++)
        {
            screen.Put(inside.Row + row, inside.Column, wrapped[offset + row], inside.Columns);
        }
    }

    /// <inheritdoc/>
    public bool Press(KeyPress key)
    {
        offset = MovementKeys.Of(key) switch
        {
            Movement.Up => offset - 1,
            Movement.Down => offset + 1,
            Movement.PageUp => offset - pageRows,
            Movement.PageDown => offset + pageRows,
            Movement.First => 0,
            Movement.Last => lastOffset,
            _ => offset,
        };
        return true;
    }
}
