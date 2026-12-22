namespace Snip.Gdu.Tui.Actions;

/// <summary>Leaves the selected item out of the totals, or takes it back in.</summary>
internal sealed class IgnoreAction : IKeyAction
{
    /// <inheritdoc/>
    public void Run(TuiSession session) => session.Browser.ToggleIgnored();
}
