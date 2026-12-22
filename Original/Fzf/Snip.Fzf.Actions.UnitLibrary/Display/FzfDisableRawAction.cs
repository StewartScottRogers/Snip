namespace Snip.Fzf.Actions.Display;

/// <summary><c>disable-raw</c>: lists only the matches.</summary>
internal sealed class FzfDisableRawAction() : FzfRawModeAction("disable-raw")
{
    /// <inheritdoc/>
    protected override bool NextState(bool isRaw) => false;
}
