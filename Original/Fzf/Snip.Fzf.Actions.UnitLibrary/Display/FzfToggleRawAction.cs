namespace Snip.Fzf.Actions.Display;

/// <summary><c>toggle-raw</c>: lists every item, or only the matches again.</summary>
internal sealed class FzfToggleRawAction() : FzfRawModeAction("toggle-raw")
{
    /// <inheritdoc/>
    protected override bool NextState(bool isRaw) => !isRaw;
}
