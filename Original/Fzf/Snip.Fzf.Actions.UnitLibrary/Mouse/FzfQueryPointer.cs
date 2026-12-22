using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>Clicks on the query, as fzf 0.76.0's <c>actMouse</c> handles them.</summary>
internal static class FzfQueryPointer
{
    /// <summary>
    /// Moves the query's cursor to a column of the prompt line, counted from the prompt's first. fzf takes a column for
    /// a rune, so after wide characters the cursor lands to the right of the click.
    /// </summary>
    public static void MoveCursor(FzfActionContext context, int column)
    {
        IFzfMouseScreen screen = context.Get<IFzfMouseScreen>();
        context.Get<IFzfQueryService>().Editor.MoveCursorTo(Math.Max(0, column - screen.PromptColumns) + screen.QueryScroll);
    }
}
