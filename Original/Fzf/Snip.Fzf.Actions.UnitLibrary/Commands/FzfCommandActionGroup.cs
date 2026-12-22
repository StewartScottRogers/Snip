using Snip.Fzf.Actions.Commands;
using Snip.Fzf.Actions.Registry;

[assembly: FzfActionGroup<FzfCommandActionGroup>]

namespace Snip.Fzf.Actions.Commands;

/// <summary>fzf 0.76.0's actions that run a command (<c>src/terminal.go</c>, MIT): <c>execute</c>, <c>execute-silent</c>, <c>execute-multi</c>, <c>become</c>, <c>reload</c> and <c>reload-sync</c>.</summary>
public sealed class FzfCommandActionGroup : IFzfActionGroup
{
    /// <inheritdoc/>
    public void Register(FzfActionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.Add(new FzfExecuteAction());
        registry.Add(new FzfExecuteSilentAction());
        registry.Add(new FzfExecuteMultiAction());
        registry.Add(new FzfBecomeAction());
        registry.Add(new FzfReloadAction());
        registry.Add(new FzfReloadSyncAction());
    }
}
