using Snip.Fzf.Actions.Display;
using Snip.Fzf.Actions.Registry;

[assembly: FzfActionGroup<FzfDisplayActionGroup>]

namespace Snip.Fzf.Actions.Display;

/// <summary>fzf 0.76.0's display actions (<c>src/terminal.go</c>, MIT): the wrap, multi-line, scroll, header and raw switches, the screen's redraw, zoom and bell, and <c>print</c>.</summary>
public sealed class FzfDisplayActionGroup : IFzfActionGroup
{
    /// <inheritdoc/>
    public void Register(FzfActionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.Add(new FzfToggleWrapAction());
        registry.Add(new FzfToggleWrapWordAction());
        registry.Add(new FzfToggleMultiLineAction());
        registry.Add(new FzfToggleHorizontalScrollAction());
        registry.Add(new FzfToggleHeaderAction());
        registry.Add(new FzfShowHeaderAction());
        registry.Add(new FzfHideHeaderAction());
        registry.Add(new FzfToggleRawAction());
        registry.Add(new FzfEnableRawAction());
        registry.Add(new FzfDisableRawAction());
        registry.Add(new FzfClearScreenAction());
        registry.Add(new FzfToggleZoomAction());
        registry.Add(new FzfBellAction());
        registry.Add(new FzfPrintAction());
    }
}
