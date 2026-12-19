namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// <c>offset-up</c> and <c>offset-down</c>, translated from their branch of fzf 0.76.0's <c>doAction</c>: the list
/// scrolls one line and the cursor stays on its entry, unless the cursor would leave the screen, when the cursor moves
/// one entry instead and the scroll offset is kept.
/// </summary>
internal static class FzfOffsetMove
{
    /// <summary>Scrolls the list one line.</summary>
    /// <param name="movement">The cursor, settings and viewport.</param>
    /// <param name="direction">+1 for <c>offset-up</c>, -1 for <c>offset-down</c>.</param>
    public static void Scroll(FzfListMovement movement, int direction)
    {
        IFzfListViewport viewport = movement.Viewport;
        int towards = movement.Settings.ListsTopDown ? -direction : direction;
        viewport.Offset += towards;
        int scrolled = viewport.Offset;
        movement.Constrain();
        if (scrolled != viewport.Offset)
        {
            viewport.Offset = scrolled;
            movement.Move(direction, allowCycle: false);
        }
    }
}
