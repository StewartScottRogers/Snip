using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;

namespace Snip.Fzf.Session.Selection;

/// <content>The multi-select marks (fzf's <c>selected</c> map, <c>selectItem</c>, <c>toggleItem</c> and the <c>*-all</c> actions).</content>
public sealed partial class FzfSelection
{
    private readonly Dictionary<int, Mark> marks = [];
    private long nextMarkOrder;

    /// <summary>Gets how many items are marked, for the info line.</summary>
    public int MarkedCount => marks.Count;

    /// <summary>Gets the marked items in the order they were marked, which is the order fzf prints them in.</summary>
    public IReadOnlyList<FzfSessionItem> Marks => [.. marks.Values.OrderBy(mark => mark.Order).Select(mark => mark.Item)];

    /// <summary>Gets how many items may be marked now: the <c>-m</c> limit, or what <see cref="ChangeMulti"/> set.</summary>
    public int Multi => settings.Multi;

    /// <summary>Changes how many items may be marked (the <c>change-multi</c> action); a different limit clears the marks.</summary>
    /// <param name="multi">The limit: 0 turns multi-select off, <see cref="int.MaxValue"/> is no limit.</param>
    public void ChangeMulti(int multi)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(multi);
        if (multi != settings.Multi)
        {
            marks.Clear();
            settings = settings with { Multi = multi };
        }
    }

    /// <summary>Tells whether an item is marked.</summary>
    /// <param name="itemIndex">The item's index among every record read.</param>
    /// <returns><see langword="true"/> when it is marked.</returns>
    public bool IsMarked(int itemIndex) => marks.ContainsKey(itemIndex);

    /// <summary>Marks an item, unless the <c>-m</c> limit is reached (fzf's <c>selectItem</c>, which checks the limit first).</summary>
    /// <param name="item">The item.</param>
    /// <returns><see langword="true"/> when the item is marked afterwards; <see langword="false"/> when the limit stopped it.</returns>
    public bool Select(FzfSessionItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (marks.Count >= settings.Multi)
        {
            return false;
        }

        marks.TryAdd(item.Index, new Mark(item, nextMarkOrder++));
        return true;
    }

    /// <summary>Unmarks an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns><see langword="true"/> when it was marked.</returns>
    public bool Deselect(FzfSessionItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return marks.Remove(item.Index);
    }

    /// <summary>Marks an unmarked item or unmarks a marked one (fzf's <c>toggleItem</c>).</summary>
    /// <param name="item">The item.</param>
    /// <returns><see langword="false"/> only when the <c>-m</c> limit stopped a mark.</returns>
    public bool Toggle(FzfSessionItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return marks.Remove(item.Index) || Select(item);
    }

    /// <summary>Toggles the item under the cursor (the <c>toggle</c> action), with multi-select on and something matched.</summary>
    /// <returns><see langword="true"/> when the mark changed.</returns>
    public bool ToggleCurrent() => settings.Multi > 0 && Current is FzfMatchedItem current && Toggle(current.Item);

    /// <summary>Marks the matches in list order until the <c>-m</c> limit (the <c>select-all</c> action).</summary>
    /// <returns><see langword="true"/> when multi-select is on.</returns>
    public bool SelectAll()
    {
        if (settings.Multi == 0)
        {
            return false;
        }

        foreach (FzfMatchedItem entry in Matches.Items)
        {
            if (!Select(entry.Item))
            {
                break;
            }
        }

        return true;
    }

    /// <summary>Unmarks the matches; marks on items the query no longer matches stay (the <c>deselect-all</c> action).</summary>
    /// <returns><see langword="true"/> when multi-select is on.</returns>
    public bool DeselectAll()
    {
        if (settings.Multi == 0)
        {
            return false;
        }

        foreach (FzfMatchedItem entry in Matches.Items)
        {
            marks.Remove(entry.Index);
        }

        return true;
    }

    /// <summary>Unmarks the marked matches, then marks the others in list order until the <c>-m</c> limit (the <c>toggle-all</c> action).</summary>
    /// <returns><see langword="true"/> when multi-select is on.</returns>
    public bool ToggleAll()
    {
        if (settings.Multi == 0)
        {
            return false;
        }

        List<FzfMatchedItem> unmarked = [.. Matches.Items.Where(entry => !marks.Remove(entry.Index))];
        foreach (FzfMatchedItem entry in unmarked)
        {
            if (!Select(entry.Item))
            {
                break;
            }
        }

        return true;
    }

    /// <summary>Unmarks every item, matched or not (the <c>clear-selection</c> action).</summary>
    /// <returns><see langword="true"/> when multi-select is on.</returns>
    public bool ClearMarks()
    {
        if (settings.Multi == 0)
        {
            return false;
        }

        marks.Clear();
        return true;
    }

    // Marks of the same items stay; --tail drops the marks of items it no longer keeps; a reload clears them, keeping
    // their --id-nth keys to restore after reload-sync.
    private void UpdateMarksForRevision(FzfMatchResult results)
    {
        if (revision.IsCompatibleWith(results.Revision))
        {
            DropMarksBefore(results.FirstKeptIndex);
        }
        else
        {
            ClearMarksForReload();
        }
    }

    private void DropMarksBefore(int firstKeptIndex)
    {
        List<int> dropped = [.. marks.Keys.Where(itemIndex => itemIndex < firstKeptIndex)];
        dropped.ForEach(itemIndex => marks.Remove(itemIndex));
    }

    private void ClearMarksForReload()
    {
        if (trackSync && marks.Count > 0)
        {
            pendingMarks = [];
            foreach (Mark mark in marks.Values.OrderBy(mark => mark.Order))
            {
                pendingMarks.TryAdd(KeyOf(mark.Item), mark.Order);
            }
        }

        marks.Clear();
    }

    // After reload-sync finishes, marks the first entry with each kept --id-nth key, in the order it was first marked.
    private void RestorePendingMarks(FzfMatchResult results)
    {
        if (pendingMarks is null || !results.IsFinal)
        {
            return;
        }

        foreach (FzfMatchedItem entry in results.Items)
        {
            if (pendingMarks.Remove(KeyOf(entry.Item), out long order))
            {
                marks[entry.Index] = new Mark(entry.Item, order);
            }
        }

        pendingMarks = null;
    }

    private sealed record Mark(FzfSessionItem Item, long Order);
}
