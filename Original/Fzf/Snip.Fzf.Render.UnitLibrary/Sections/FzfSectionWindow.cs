using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// The window a section draws its lines in, fzf 0.76.0's <c>tui.Window</c> with <c>Terminal.move</c> (<c>src/terminal.go</c>,
/// MIT): lines are counted from the edge nearest the prompt's end of the screen.
/// </summary>
/// <param name="Frame">The frame.</param>
/// <param name="Area">The window's rectangle.</param>
/// <param name="CountsFromTop">Whether line 0 is the top row rather than the bottom one.</param>
/// <param name="Plain">What the window prints plain text and blanks in: the default colour on its background.</param>
internal sealed record FzfSectionWindow(ScreenFrame Frame, FzfRectangle Area, bool CountsFromTop, CellStyle Plain)
{
    /// <summary>Whether nothing can be drawn in the window.</summary>
    public bool IsEmpty => Area.Width == 0 || Area.Height == 0;

    /// <summary>The window of <paramref name="section"/> on <paramref name="background"/>, or the list's when it has none of its own.</summary>
    public static FzfSectionWindow Of(ScreenFrame frame, FzfScreenLayout layout, FzfSection? section, CellStyle background, FzfLayout direction, FzfStyles styles)
    {
        CellStyle ground = section is null ? styles.ListText : background;
        return new FzfSectionWindow(
            frame,
            (section ?? layout.List).Content,
            direction == FzfLayout.Reverse,
            new CellStyle(TerminalColour.Default, ground.Background, CellAttributes.None));
    }

    /// <summary>The frame row of <paramref name="line"/>.</summary>
    public int RowOf(int line) => CountsFromTop ? Area.Top + line : Area.Top + Area.Height - 1 - line;

    /// <summary>Whether <paramref name="line"/> is in the window.</summary>
    public bool Holds(int line) => line < Area.Height;

    /// <summary>Blanks <paramref name="line"/> and gives a writer at its start (<c>move</c> with <c>clear</c>).</summary>
    public FzfRowWriter Clear(int line)
    {
        WriterAt(line, 0).Fill(Area.Width, Plain);
        return WriterAt(line, 0);
    }

    /// <summary>A writer from <paramref name="column"/> of <paramref name="line"/> to the window's right edge; what falls outside the frame is not drawn.</summary>
    public FzfRowWriter WriterAt(int line, int column)
    {
        int row = RowOf(line);
        int left = Area.Left + column;
        int columns = row < Frame.Size.Rows ? Math.Min(Area.Width - column, Frame.Size.Columns - left) : 0;
        return new FzfRowWriter(Frame, row, left, columns);
    }
}
