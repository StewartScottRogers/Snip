using Snip.Fzf.Actions.Mouse;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Options;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;

namespace Snip.Fzf.Finder.Settings;

/// <summary>The finder's screen as the mouse finds sections and items on it.</summary>
/// <param name="session">The finder's state.</param>
internal sealed class FzfMouseScreen(FzfFinderSession session) : IFzfMouseScreen
{
    /// <inheritdoc/>
    public FzfScreenLayout Layout => session.Display.Layout;

    /// <inheritdoc/>
    public FzfLayoutSettings LayoutSettings => session.Display.Look.Layout;

    /// <inheritdoc/>
    public int SignColumns => session.Display.Look.List.SignColumns;

    /// <inheritdoc/>
    public int PromptColumns => FzfDisplayWidth.Of(FzfListItem.FromAnsi(session.Display.Look.Input.Prompt).Text);

    /// <inheritdoc/>
    public int QueryScroll => session.Display.QueryScroll;

    /// <inheritdoc/>
    public int AverageItemLines => session.Display.AverageLines;

    /// <inheritdoc/>
    public int? ItemPositionAt(int line)
    {
        FzfFinderDisplay display = session.Display;
        int firstLine = 0;
        for (int position = display.Offset; position < session.Selection.Results.Count; position++)
        {
            int nextLine = firstLine + display.MeasureItem(position, display.MaxItems - firstLine).Lines;
            if (line < nextLine)
            {
                return line < nextLine - display.Gap ? position : 0;
            }

            firstLine = nextLine;
        }

        return null;
    }
}
