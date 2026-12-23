using System.Globalization;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>What the deletion keys remember during one run of the UI (<see cref="TuiSession.StateOf"/>).</summary>
internal sealed class DeletionState
{
    private Action? quit;
    private DeletionProgress? running;
    private bool isGuarding;

    /// <summary>Gets or sets a value indicating whether to ask before anything is deleted: until the user answers "don't ask me again".</summary>
    public bool AsksFirst { get; set; } = true;

    /// <summary>Notes that a deletion of one or more items has begun, and holds up quitting until it has ended.</summary>
    /// <param name="session">The UI.</param>
    /// <param name="progress">How far it has come.</param>
    public void Begin(TuiSession session, DeletionProgress progress)
    {
        running = progress;
        if (!isGuarding)
        {
            isGuarding = true;
            session.GuardQuitting(quitNow => AskToQuit(session, quitNow));
        }
    }

    /// <summary>Notes that the deletion has ended, and quits when that was waited for.</summary>
    public void End()
    {
        running = null;
        quit?.Invoke();
    }

    private bool AskToQuit(TuiSession session, Action quitNow)
    {
        if (running is null)
        {
            return false;
        }

        // gdu counts the items not deleted yet, so this can be one of several.
        int remaining = running.RemainingItems;
        string question = remaining == 1
            ? "A deletion is still running.\n\nQuitting now leaves it undone, half removed."
            : string.Create(CultureInfo.InvariantCulture, $"{remaining} deletions are still running.\n\nQuitting now leaves them undone, and an item being deleted half removed.");
        session.OpenDialog(session.Theme.ErrorBackground, question, ["quit when done", "quit now", "cancel"], answer =>
        {
            if (answer == 0)
            {
                session.ShowMessage(" Quitting once the deletions are done");
                QuitOnceEnded(quitNow);
            }
            else if (answer == 1)
            {
                quitNow();
            }
        });
        return true;
    }

    private void QuitOnceEnded(Action quitNow)
    {
        quit = quitNow;
        if (running is null)
        {
            quitNow();
        }
    }
}
