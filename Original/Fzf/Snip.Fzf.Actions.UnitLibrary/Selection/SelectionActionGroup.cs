using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Actions.Selection;

[assembly: FzfActionGroup<SelectionActionGroup>]

namespace Snip.Fzf.Actions.Selection;

/// <summary>
/// fzf 0.76.0's selection, accept and abort actions (<c>src/terminal.go</c>, MIT): marking, accepting, aborting,
/// excluding items, and the sort, search, input and tracking switches. The accept and abort actions hand an
/// <see cref="FzfExitRequest"/> to <see cref="IFzfExitRequests"/> and stop the action list.
/// </summary>
public sealed class SelectionActionGroup : IFzfActionGroup
{
    /// <inheritdoc/>
    public void Register(FzfActionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        IFzfAction[] actions =
        [
            new AcceptAction(), new AcceptNonEmptyAction(), new AcceptOrPrintQueryAction(), new AbortAction(), new CancelAction(),
            new CloseAction(), new IgnoreAction(), new SelectAction(), new DeselectAction(), new ToggleAction(),
            new MultiToggleDownAction(), new MultiToggleUpAction(), new ToggleDownAction(), new ToggleUpAction(),
            new ToggleInAction(), new ToggleOutAction(), new SelectAllAction(), new DeselectAllAction(), new ToggleAllAction(),
            new ClearSelectionAction("clear-selection"), new ClearSelectionAction("clear-multi"), new ExcludeAction(),
            new ExcludeMultiAction(), new ToggleSortAction(), new EnableSearchAction(), new DisableSearchAction(),
            new ToggleSearchAction(), new ToggleInputAction(), new HideInputAction(), new ShowInputAction(),
            new ToggleTrackAction(), new ToggleTrackCurrentAction(), new TrackCurrentAction("track-current"),
            new TrackCurrentAction("track"), new UntrackCurrentAction(),
        ];
        foreach (IFzfAction action in actions)
        {
            registry.Add(action);
        }
    }
}
