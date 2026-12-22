namespace Snip.Fzf.Actions.Display;

/// <summary><c>toggle-zoom</c>: enlarges a <c>--height</c> finder to the whole terminal, or back (measured: <c>FZF_LINES</c> 5, 12, 5 on 12 rows, with a <c>resize</c> each time); a full-screen one zooms its floating pane.</summary>
internal sealed class FzfToggleZoomAction() : FzfDisplayAction<IFzfScreen>("toggle-zoom")
{
    /// <inheritdoc/>
    protected override void Change(IFzfScreen screen)
    {
        if (screen.IsFullScreen)
        {
            screen.ToggleFloatingPaneZoom();
        }
        else
        {
            screen.IsZoomed = !screen.IsZoomed;
        }
    }
}
