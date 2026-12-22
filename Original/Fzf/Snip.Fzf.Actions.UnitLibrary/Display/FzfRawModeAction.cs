using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Display;

/// <summary>
/// An action that turns raw mode on or off, translated from <c>actToggleRaw</c> in fzf 0.76.0's <c>src/terminal.go</c>
/// (MIT). The cursor stays on its item and on its screen row. Leaving raw mode on an item that does not match moves
/// the cursor to the nearest match, the one after it when two are as near, and unmarks the items that do not match
/// (measured; the <c>multi</c> event is not raised for that).
/// </summary>
/// <param name="name">The action's <c>--bind</c> name.</param>
internal abstract class FzfRawModeAction(string name) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(action);
        IFzfRawSwitch raw = context.Get<IFzfRawSwitch>();
        bool turnOn = NextState(raw.IsRaw);
        if (turnOn != raw.IsRaw)
        {
            raw.IsRaw = turnOn;
            SwitchList(raw, context.Get<FzfSelection>(), context.Get<IFzfListViewport>());
        }

        return ValueTask.FromResult(FzfActionResult.Continue);
    }

    /// <summary>Whether raw mode is on after the action.</summary>
    /// <param name="isRaw">Whether it is on before.</param>
    /// <returns>The new state.</returns>
    protected abstract bool NextState(bool isRaw);

    private static void SwitchList(IFzfRawSwitch raw, FzfSelection selection, IFzfListViewport viewport)
    {
        int cursor = selection.Cursor;
        int row = cursor - viewport.Offset;
        int? itemIndex = raw.IsRaw ? ListAllItems(raw, selection) : ListMatches(raw, selection);

        // ApplyResults moves a --track cursor by its own rule for new results; here it follows the item found above.
        if (itemIndex is not int index)
        {
            selection.SetCursor(cursor);
            return;
        }

        selection.SetCursor(selection.Results.FindIndex(index));
        viewport.Offset = Math.Max(0, selection.Cursor - row);
    }

    // Gives back the item the cursor stays on, or null when nothing was listed.
    private static int? ListAllItems(IFzfRawSwitch raw, FzfSelection selection)
    {
        int? itemIndex = selection.Current?.Index;
        selection.ApplyResults(raw.AllItems);
        return itemIndex;
    }

    // Gives back the item the cursor moves to: the nearest match, or the current item when nothing matches.
    private static int? ListMatches(IFzfRawSwitch raw, FzfSelection selection)
    {
        HashSet<int> matches = [.. raw.Matches.Items.Select(entry => entry.Index)];
        int? itemIndex = NearestMatch(selection.Results.Items, selection.Cursor, matches) ?? selection.Current?.Index;
        selection.ApplyResults(raw.Matches);
        UnmarkAllBut(matches, selection);
        return itemIndex;
    }

    // The matching entry nearest the cursor, its own included; at one distance the later entry wins.
    private static int? NearestMatch(IReadOnlyList<FzfMatchedItem> items, int cursor, HashSet<int> matches) => Enumerable.Range(0, items.Count)
        .Where(position => matches.Contains(items[position].Index))
        .OrderBy(position => Math.Abs(position - cursor))
        .ThenByDescending(position => position)
        .Select(position => (int?)items[position].Index)
        .FirstOrDefault();

    private static void UnmarkAllBut(HashSet<int> matches, FzfSelection selection)
    {
        foreach (FzfSessionItem item in selection.Marks.Where(item => !matches.Contains(item.Index)))
        {
            selection.Deselect(item);
        }
    }
}
