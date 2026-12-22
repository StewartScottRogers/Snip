using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Actions.Suspend;

[assembly: FzfActionGroup<FzfSuspendActionGroup>]

namespace Snip.Fzf.Actions.Suspend;

/// <summary>fzf 0.76.0's suspend action (<c>src/terminal.go</c>, MIT), which only its default keymap reaches.</summary>
public sealed class FzfSuspendActionGroup : IFzfActionGroup
{
    /// <inheritdoc/>
    public void Register(FzfActionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.Add(new FzfSuspendAction());
    }
}
