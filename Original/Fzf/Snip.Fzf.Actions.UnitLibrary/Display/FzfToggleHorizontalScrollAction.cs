namespace Snip.Fzf.Actions.Display;

/// <summary><c>toggle-hscroll</c>: shows long lines from their start, or scrolled to their match again (measured).</summary>
internal sealed class FzfToggleHorizontalScrollAction() : FzfDisplayAction<IFzfDisplaySettings>("toggle-hscroll")
{
    /// <inheritdoc/>
    protected override void Change(IFzfDisplaySettings settings) => settings.IsHorizontallyScrolled = !settings.IsHorizontallyScrolled;
}
