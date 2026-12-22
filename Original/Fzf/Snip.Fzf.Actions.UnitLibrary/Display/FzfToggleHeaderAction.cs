namespace Snip.Fzf.Actions.Display;

/// <summary><c>toggle-header</c>: hides the header and the header lines, or shows them (measured).</summary>
internal sealed class FzfToggleHeaderAction() : FzfDisplayAction<IFzfDisplaySettings>("toggle-header")
{
    /// <inheritdoc/>
    protected override void Change(IFzfDisplaySettings settings) => settings.IsHeaderShown = !settings.IsHeaderShown;
}
