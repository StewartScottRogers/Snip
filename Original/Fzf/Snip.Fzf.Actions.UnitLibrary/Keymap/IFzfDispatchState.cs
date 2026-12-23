namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// What <see cref="FzfActionDispatcher"/> reads of the finder: the query and marks it compares before and after a round
/// of actions to raise <c>change</c> and <c>multi</c>, whether <c>wait</c> has a search to wait for, and the two states in which fzf 0.76.0's <c>doAction</c> holds
/// actions back. The finder provides it in the <see cref="Registry.FzfActionContext"/>, and must implement every member:
/// the defaults describe a finder that never searches or waits for a tracked item and always shows its input section, whatever the length of its query.
/// </summary>
public interface IFzfDispatchState
{
    /// <summary>The query as typed now.</summary>
    string Query { get; }

    /// <summary>A number that changes whenever the marked items change.</summary>
    long MarksVersion { get; }

    /// <summary>Whether the cursor waits for its tracked item during a reload (<c>FzfSelection.IsTrackBlocked</c>), so most actions are skipped.</summary>
    bool IsTrackBlocked => false;

    /// <summary>Whether the input section is hidden (<c>IFzfInputSwitch.IsInputHidden</c>), so no action changes the query.</summary>
    bool IsInputHidden => false;

    /// <summary>
    /// Whether a search is running, or an action of the round going on has asked for one other than by changing the query
    /// (<c>reload</c>, <c>search</c>, <c>exclude</c>, <c>enable-search</c>), so <c>wait</c> has something to wait for. True
    /// from that action, or from the end of a round that changed the query, until the final result.
    /// </summary>
    bool IsSearchPending => false;

    /// <summary>Stops waiting for the tracked item (<c>FzfSelection.UnblockTrack</c>); called for <c>abort</c> and <c>cancel</c> while <see cref="IsTrackBlocked"/>.</summary>
    void UnblockTrack()
    {
    }

    /// <summary>Puts back the query an action started with and moves the cursor to its end (<c>FzfQueryEditor.ChangeQuery</c>); called after each action while <see cref="IsInputHidden"/>.</summary>
    /// <param name="query">The query before the action.</param>
    void RestoreQuery(string query)
    {
    }

    /// <summary>
    /// Cuts a query that is too long to the length fzf's <c>truncateQuery</c> leaves, unless <see cref="IsInputHidden"/>; called
    /// once the actions of a round have run, before the query is compared to raise <c>change</c>.
    /// </summary>
    void TruncateQuery()
    {
    }
}
