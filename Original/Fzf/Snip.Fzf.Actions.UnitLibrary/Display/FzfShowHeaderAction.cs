namespace Snip.Fzf.Actions.Display;

/// <summary><c>show-header</c>: shows the header and the header lines.</summary>
internal sealed class FzfShowHeaderAction() : FzfDisplayAction<IFzfDisplaySettings>("show-header")
{
    /// <inheritdoc/>
    protected override void Change(IFzfDisplaySettings settings) => settings.IsHeaderShown = true;
}
