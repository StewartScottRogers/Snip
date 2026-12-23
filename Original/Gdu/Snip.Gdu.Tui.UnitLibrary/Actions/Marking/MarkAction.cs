using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui.Actions.Marking;

/// <summary>Marks the selected item for the deletion keys and the p key, or unmarks it, and selects the next row, as gdu's <c>handleMark</c>.</summary>
internal sealed class MarkAction : IKeyAction
{
    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        if (session.Browser.SelectedItem is DiskItem item)
        {
            session.Browser.ToggleMark(item);
            session.Browser.Move(Movement.Down);
        }
    }
}
