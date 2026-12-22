namespace Snip.Gdu.Tui.Actions;

/// <summary>
/// What one key does while the listing has the keys. One object serves every run of the UI, so what an action
/// remembers is kept in the session (<see cref="TuiSession.StateOf"/>), and what it needs of the machine beyond
/// <see cref="TuiMachine"/> - files, say - comes through its constructor, where a test gives a fake.
/// </summary>
internal interface IKeyAction
{
    /// <summary>Does it.</summary>
    /// <param name="session">The UI it acts on: its public members open pages, ask, scan, run programs and more.</param>
    void Run(TuiSession session);
}
