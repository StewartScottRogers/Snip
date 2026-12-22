namespace Snip.Fzf.Actions.Display;

/// <summary><c>hide-header</c>: hides the header and the header lines.</summary>
internal sealed class FzfHideHeaderAction() : FzfDisplayAction<IFzfDisplaySettings>("hide-header")
{
    /// <inheritdoc/>
    protected override void Change(IFzfDisplaySettings settings) => settings.IsHeaderShown = false;
}
