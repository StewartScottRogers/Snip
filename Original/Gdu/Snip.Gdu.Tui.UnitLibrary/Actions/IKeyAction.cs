namespace Snip.Gdu.Tui.Actions;

/// <summary>What one key does while the listing is shown and nothing over it.</summary>
internal interface IKeyAction
{
    /// <summary>Does it.</summary>
    /// <param name="session">The UI it acts on.</param>
    void Run(TuiSession session);
}
