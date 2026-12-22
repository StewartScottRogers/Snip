using Snip.Fzf.Actions.Mouse;
using Snip.Fzf.Actions.Registry;

[assembly: FzfActionGroup<FzfMouseActionGroup>]

namespace Snip.Fzf.Actions.Mouse;

/// <summary>The one action only the mouse runs: <c>left-click</c>'s default, <see cref="FzfClickAction"/>.</summary>
public sealed class FzfMouseActionGroup : IFzfActionGroup
{
    /// <inheritdoc/>
    public void Register(FzfActionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.Add(new FzfClickAction());
    }
}
