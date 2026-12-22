using Snip.Fzf.Actions.Preview;
using Snip.Fzf.Actions.Registry;

[assembly: FzfActionGroup<FzfPreviewActionGroup>]

namespace Snip.Fzf.Actions.Preview;

/// <summary>fzf 0.76.0's preview actions (<c>src/terminal.go</c>, MIT), all over the finder's <see cref="FzfPreviewWindow"/>.</summary>
public sealed class FzfPreviewActionGroup : IFzfActionGroup
{
    /// <inheritdoc/>
    public void Register(FzfActionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.Add(new FzfPreviewOnceAction());
        registry.Add(new FzfChangePreviewAction());
        registry.Add(new FzfChangePreviewWindowAction());
        registry.Add(new FzfRefreshPreviewAction());
        registry.Add(new FzfTogglePreviewAction());
        registry.Add(new FzfShowPreviewAction());
        registry.Add(new FzfHidePreviewAction());
        registry.Add(new FzfTogglePreviewWrapAction());
        registry.Add(new FzfTogglePreviewWrapWordAction());
        registry.Add(new FzfPreviewUpAction());
        registry.Add(new FzfPreviewDownAction());
        registry.Add(new FzfPreviewPageUpAction());
        registry.Add(new FzfPreviewPageDownAction());
        registry.Add(new FzfPreviewHalfPageUpAction());
        registry.Add(new FzfPreviewHalfPageDownAction());
        registry.Add(new FzfPreviewTopAction());
        registry.Add(new FzfPreviewBottomAction());
    }
}
