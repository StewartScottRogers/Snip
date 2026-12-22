namespace Snip.Fzf.Actions.Display;

/// <summary><c>enable-raw</c>: lists every item, the matches among them.</summary>
internal sealed class FzfEnableRawAction() : FzfRawModeAction("enable-raw")
{
    /// <inheritdoc/>
    protected override bool NextState(bool isRaw) => true;
}
