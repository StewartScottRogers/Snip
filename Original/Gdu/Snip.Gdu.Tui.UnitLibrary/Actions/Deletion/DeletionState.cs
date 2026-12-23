namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>What the deletion keys remember during one run of the UI (<see cref="TuiSession.StateOf"/>).</summary>
internal sealed class DeletionState
{
    private Action? quit;
    private bool isRunning;
    private bool isGuarding;

    /// <summary>Gets or sets a value indicating whether to ask before anything is deleted: until the user answers "don't ask me again".</summary>
    public bool AsksFirst { get; set; } = true;

    /// <summary>Notes that a deletion has begun, and holds up quitting until it has ended.</summary>
    /// <param name="session">The UI.</param>
    public void Begin(TuiSession session)
    {
        isRunning = true;
        if (!isGuarding)
        {
            isGuarding = true;
            session.GuardQuitting(quitNow => AskToQuit(session, quitNow));
        }
    }

    /// <summary>Notes that the deletion has ended, and quits when that was waited for.</summary>
    public void End()
    {
        isRunning = false;
        quit?.Invoke();
    }

    private bool AskToQuit(TuiSession session, Action quitNow)
    {
        if (!isRunning)
        {
            return false;
        }

        const string Question = "A deletion is still running.\n\nQuitting now leaves it undone, half removed.";
        session.OpenDialog(session.Theme.ErrorBackground, Question, ["quit when done", "quit now", "cancel"], answer =>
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
        if (!isRunning)
        {
            quitNow();
        }
    }
}
