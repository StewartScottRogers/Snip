using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Registry;

[assembly: FzfActionGroup<FzfEditingActionGroup>]

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// fzf 0.76.0's query-editing actions (<c>doAction</c> in <c>src/terminal.go</c>, MIT): cursor motion within the
/// query, deletions and kills, <c>yank</c>, <c>put</c>, <c>change-query</c>, <c>replace-query</c>, <c>clear-query</c>,
/// <c>print-query</c> and <c>search</c>, each over the <see cref="IFzfQueryService"/> the finder provides. fzf 0.76.0
/// has no <c>transpose-chars</c> (measured: <c>unknown action: transpose-chars</c>, exit 2), so none is registered.
/// </summary>
public sealed class FzfEditingActionGroup : IFzfActionGroup
{
    /// <inheritdoc/>
    public void Register(FzfActionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.Add(new FzfBackwardCharAction());
        registry.Add(new FzfForwardCharAction());
        registry.Add(new FzfBackwardWordAction());
        registry.Add(new FzfForwardWordAction());
        registry.Add(new FzfBackwardSubwordAction());
        registry.Add(new FzfForwardSubwordAction());
        registry.Add(new FzfBeginningOfLineAction());
        registry.Add(new FzfEndOfLineAction());
        registry.Add(new FzfBackwardDeleteCharAction());
        registry.Add(new FzfBackwardDeleteCharEofAction());
        registry.Add(new FzfDeleteCharAction());
        registry.Add(new FzfDeleteCharEofAction());
        registry.Add(new FzfBackwardKillWordAction());
        registry.Add(new FzfBackwardKillSubwordAction());
        registry.Add(new FzfKillWordAction());
        registry.Add(new FzfKillSubwordAction());
        registry.Add(new FzfKillLineAction());
        registry.Add(new FzfUnixLineDiscardAction("unix-line-discard"));
        registry.Add(new FzfUnixLineDiscardAction("line-discard"));
        registry.Add(new FzfUnixWordRuboutAction("unix-word-rubout"));
        registry.Add(new FzfUnixWordRuboutAction("word-rubout"));
        registry.Add(new FzfYankAction());
        registry.Add(new FzfClearQueryAction());
        registry.Add(new FzfPutAction());
        registry.Add(new FzfChangeQueryAction());
        registry.Add(new FzfReplaceQueryAction());
        registry.Add(new FzfPrintQueryAction());
        registry.Add(new FzfSearchAction());
    }
}
