using Snip.Fzf.Session.Matching;

namespace Snip.Fzf.Session.Selection;

/// <summary>
/// The cursor, the multi-select marks and <c>--track</c> over the current result list, translated from fzf 0.76.0's
/// <c>Terminal</c> (<c>src/terminal.go</c>: <c>UpdateList</c>, <c>vmove</c>, <c>vset</c>, <c>selectItem</c> and the
/// tracking actions), so the actions and the renderer work on one model.
/// </summary>
/// <remarks>
/// The cursor is a position in <see cref="Results"/>, 0 the first entry (the bottom row in the default layout). It keeps
/// its position when the results change unless tracking moves it to its item (measured with fzf 0.76.0 under a
/// pseudo-terminal: on <c>xa ya za a</c>, Up Up then <c>a</c> accepts <c>ya</c>, and <c>za</c> under <c>--track</c>).
/// The scroll offset is the renderer's.
/// </remarks>
public sealed partial class FzfSelection
{
    private FzfSelectionSettings settings;
    private FzfRevision revision;

    /// <summary>Initializes a new instance of the <see cref="FzfSelection"/> class over an empty result list.</summary>
    /// <param name="settings">Multi-select, <c>--track</c> and <c>--id-nth</c>.</param>
    public FzfSelection(FzfSelectionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        this.settings = settings;
        Tracking = settings.Track ? FzfTracking.Global : FzfTracking.Disabled;
    }

    /// <summary>Gets the result list the cursor moves over.</summary>
    public FzfMatchResult Results { get; private set; } = FzfMatchResult.Empty;

    /// <summary>Gets the cursor's position in <see cref="Results"/>.</summary>
    public int Cursor { get; private set; }

    /// <summary>Gets the entry under the cursor, or <see langword="null"/> when nothing matched.</summary>
    public FzfMatchedItem? Current => Cursor >= 0 && Cursor < Results.Count ? Results.Items[Cursor] : null;

    /// <summary>Gets the matches: <see cref="Results"/>, or under <c>--raw</c> those among them.</summary>
    public FzfMatchResult Matches => Results.Matches ?? Results;

    /// <summary>Gets how many items matched, for the info line.</summary>
    public int MatchedCount => Matches.Count;

    /// <summary>Gets how many items the empty query lists, for the info line.</summary>
    public int TotalCount => Results.TotalCount;

    /// <summary>
    /// Replaces the result list (fzf's <c>UpdateList</c>). Under tracking the cursor moves to the item it was on, or to
    /// the item <c>--id-nth</c> named before a reload; a <c>track-current</c> item that left the results ends tracking.
    /// Marks survive a new list of the same items, lose the items <c>--tail</c> dropped, and are cleared by a reload
    /// (restored by <c>--id-nth</c> after <c>reload-sync</c>).
    /// </summary>
    /// <param name="results">The new result list.</param>
    /// <param name="endsReload">
    /// Whether these results may end the wait for the tracked item (<see cref="IsTrackBlocked"/>); <see langword="false"/> for those of
    /// a search that was under way when the reload was asked for, whose items the reload replaces.
    /// </param>
    public void ApplyResults(FzfMatchResult results, bool endsReload = true)
    {
        ArgumentNullException.ThrowIfNull(results);
        int? trackedIndex = TrackedItemIndex(results);
        Results = results;
        UpdateMarksForRevision(results);
        revision = results.Revision;
        if (trackKey is not null && endsReload && (!trackSync || results.IsFinal))
        {
            FindTrackedKey(results);
        }
        else if (trackedIndex is int itemIndex)
        {
            FollowItem(results, itemIndex);
        }

        RestorePendingMarks(results);
        Cursor = Constrain(Cursor, 0, Math.Max(0, results.Count - 1));
    }

    // fzf's util.Constrain: the lower bound wins only when below it, so an empty list's upper bound -1 can win.
    private static int Constrain(int value, int minimum, int maximum) => value < minimum ? minimum : Math.Min(value, maximum);

    // The item the cursor follows: under tracking, its current item, or the new list's first when the old was empty.
    private int? TrackedItemIndex(FzfMatchResult results)
    {
        if (Tracking.IsDisabled || !revision.IsCompatibleWith(results.Revision))
        {
            return null;
        }

        return Results.Count > 0 ? Results.Items[Cursor].Index : results.First?.Index;
    }

    private void FollowItem(FzfMatchResult results, int itemIndex)
    {
        int position = results.FindIndex(itemIndex);
        if (position >= 0)
        {
            Cursor = position;
        }
        else if (Tracking.IsCurrent)
        {
            Tracking = FzfTracking.Disabled;
        }
    }
}
