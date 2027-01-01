using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Loading;

/// <summary>gdu's box while it reads an export (<c>-f</c>). It takes every key but q, Q and Ctrl+C, and does nothing with them.</summary>
/// <param name="theme">The colours.</param>
internal sealed class ReadingBox(TuiTheme theme) : IPage
{
    // gdu puts it ten rows down whatever the height of the terminal.
    private const int BoxRow = 10;
    private const int BoxHeight = 8;

    /// <summary>Shows the box while an export is read beside the UI, then lists what was read, or shows why there is nothing.</summary>
    /// <param name="session">The UI.</param>
    /// <param name="read">Reads the export.</param>
    public static void Open(TuiSession session, Func<TreeLoadResult> read)
    {
        ReadingBox box = new(session.Theme);
        session.OpenPage(box);
        session.RunBeside(read, result =>
        {
            session.ClosePage(box);
            session.List(result);
        });
    }

    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen)
    {
        int left = screen.Columns / 52;
        ScreenArea area = new(BoxRow, left, BoxHeight, (screen.Columns - left) * 50 / 51);
        BoxFrame.Draw(screen, area, theme.Box, theme.Box, hasFocus: false);
        BoxFrame.DrawTitle(screen, area, " Reading... ", theme.BoxTitle);
        ScreenArea inside = area.Inside(3);
        foreach ((int index, StyledText line) in new StyledText().Append("Reading analysis from file...", theme.BoxText).Wrap(inside.Columns).Take(inside.Rows).Index())
        {
            screen.Put(inside.Row + index, inside.Column, line, inside.Columns);
        }
    }

    /// <inheritdoc/>
    public bool Press(KeyPress key) => key.Kind != KeyKind.Interrupt && key.Character is not ('q' or 'Q');
}
