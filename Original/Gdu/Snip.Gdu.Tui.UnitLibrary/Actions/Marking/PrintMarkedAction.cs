using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Actions.Marking;

/// <summary>Keeps the marked items' paths, in the order listed, to print once the UI has ended, and unmarks them, as gdu's <c>printMarked</c>.</summary>
internal sealed class PrintMarkedAction : IKeyAction
{
    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        foreach (DiskItem item in session.Browser.MarkedRows())
        {
            session.PrintAfterQuitting(item.FullPath);
        }

        session.Browser.UnmarkAll();
    }
}
