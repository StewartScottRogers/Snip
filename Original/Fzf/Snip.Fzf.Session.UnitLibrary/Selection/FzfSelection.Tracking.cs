using System.Text;
using Snip.Fzf.Filter;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;

namespace Snip.Fzf.Session.Selection;

/// <content><c>--track</c>, the tracking actions and <c>--id-nth</c> across a reload.</content>
public sealed partial class FzfSelection
{
    private string? trackKey;
    private bool trackSync;
    private Dictionary<string, long>? pendingMarks;

    /// <summary>Gets whether and what the cursor follows when the results change.</summary>
    public FzfTracking Tracking { get; private set; }

    /// <summary>
    /// Gets a value indicating whether a reload is under way and the cursor waits for the item with the
    /// <c>--id-nth</c> key it was on: the renderer hides the cursor meanwhile.
    /// </summary>
    public bool IsTrackBlocked => trackKey is not null;

    /// <summary>
    /// Notes a reload (<c>reload</c>, or <c>reload-sync</c> when <paramref name="sync"/>). With <c>--id-nth</c> and
    /// tracking on, the cursor will look for the item with its current item's key; after <c>reload-sync</c> it looks
    /// only once every record is read, and the marks are restored by key.
    /// </summary>
    /// <param name="sync">Whether the reload is <c>reload-sync</c>.</param>
    public void BeginReload(bool sync)
    {
        if (settings.IdNth.Count == 0)
        {
            return;
        }

        trackSync = sync;
        if (!Tracking.IsDisabled && Current is FzfMatchedItem current)
        {
            trackKey = KeyOf(current.Item);
        }
    }

    /// <summary>
    /// Stops waiting for the tracked item (<see cref="IsTrackBlocked"/>), leaving tracking as it is: what <c>abort</c> and
    /// <c>cancel</c> do during the wait instead of ending the finder.
    /// </summary>
    public void UnblockTrack() => trackKey = null;

    /// <summary>Turns <c>--track</c> on or off (the <c>toggle-track</c> action); <c>track-current</c> stays as it is.</summary>
    public void ToggleTrack()
    {
        if (!Tracking.IsCurrent)
        {
            Tracking = Tracking.IsGlobal ? FzfTracking.Disabled : FzfTracking.Global;
        }

        trackKey = null;
    }

    /// <summary>Follows the current item, or stops following it (the <c>toggle-track-current</c> action); <c>--track</c> stays on.</summary>
    public void ToggleTrackCurrent()
    {
        if (Tracking.IsCurrent)
        {
            Tracking = FzfTracking.Disabled;
        }
        else if (Tracking.IsDisabled)
        {
            Tracking = FzfTracking.Current(Current?.Index);
        }

        trackKey = null;
    }

    /// <summary>Follows the current item (the <c>track-current</c> action), unless <c>--track</c> is on, which wins.</summary>
    public void TrackCurrent()
    {
        if (!Tracking.IsGlobal)
        {
            Tracking = FzfTracking.Current(Current?.Index);
        }
    }

    /// <summary>Stops following the current item (the <c>untrack-current</c> action); <c>--track</c> stays on.</summary>
    public void UntrackCurrent()
    {
        if (Tracking.IsCurrent)
        {
            Tracking = FzfTracking.Disabled;
        }

        trackKey = null;
    }

    // fzf's trackKeyFor: the --id-nth fields of the record as read (without colour codes under --ansi), joined, with the
    // last delimiter removed - which is what --accept-nth prints, so the filter's item builds it.
    private string KeyOf(FzfSessionItem item)
    {
        FzfFilterSettings keySettings = new() { AcceptNth = settings.IdNth, Delimiter = settings.Delimiter, Ansi = settings.Ansi };
        return Encoding.UTF8.GetString(FzfFilterItem.Create(item.Index, Encoding.UTF8.GetBytes(item.OriginalText), keySettings).Printed);
    }

    // Puts the cursor on the first entry with the tracked key; stops looking once found or once every record is read.
    private void FindTrackedKey(FzfMatchResult results)
    {
        int position = results.Items.ToList().FindIndex(entry => KeyOf(entry.Item) == trackKey);
        if (position >= 0)
        {
            Cursor = position;
            Tracking = Tracking.IsCurrent ? FzfTracking.Current(results.Items[position].Index) : Tracking;
        }

        if (position >= 0 || results.IsFinal)
        {
            trackKey = null;
        }
    }
}
