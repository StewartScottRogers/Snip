using Snip.Fzf.Actions.History;
using Snip.Fzf.Actions.Registry;

[assembly: FzfActionGroup<FzfHistoryActionGroup>]

namespace Snip.Fzf.Actions.History;

/// <summary>fzf 0.76.0's query history actions (<c>src/terminal.go</c>, MIT).</summary>
public sealed class FzfHistoryActionGroup : IFzfActionGroup
{
    /// <inheritdoc/>
    public void Register(FzfActionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.Add(new FzfPreviousHistoryAction("prev-history"));
        registry.Add(new FzfPreviousHistoryAction("previous-history"));
        registry.Add(new FzfNextHistoryAction());
    }
}
