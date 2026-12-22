namespace Snip.Fzf.Actions.Display;

/// <summary>The terminal screen as <c>bell</c>, <c>clear-screen</c> and <c>toggle-zoom</c> use it.</summary>
public interface IFzfScreen
{
    /// <summary>Gets a value indicating whether the finder fills the terminal: no <c>--height</c> was given.</summary>
    bool IsFullScreen { get; }

    /// <summary>
    /// Gets or sets a value indicating whether a <c>--height</c> finder is enlarged to the whole terminal. The finder
    /// redraws and raises <c>resize</c> when it changes, and leaves the final screen in the original area when it ends.
    /// </summary>
    bool IsZoomed { get; set; }

    /// <summary>Zooms the floating tmux or Zellij pane the finder runs in, or back; nothing outside such a pane.</summary>
    void ToggleFloatingPaneZoom();

    /// <summary>Clears the screen and draws every section again (fzf's <c>reqFullRedraw</c>).</summary>
    void ClearAndRedraw();

    /// <summary>Rings the terminal's bell once (U+0007).</summary>
    void RingBell();
}
