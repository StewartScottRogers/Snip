namespace Snip.Fzf.Render.List;

/// <summary>
/// Exactly what the result list shows: the results from the scroll offset on, in list order, and which of them holds
/// the cursor.
/// </summary>
/// <param name="Items">The visible results, the first one at the scroll offset.</param>
/// <param name="CurrentIndex">The index in <paramref name="Items"/> of the line the cursor is on, or -1 when it is on none of them.</param>
public sealed record FzfListView(IReadOnlyList<FzfListItem> Items, int CurrentIndex)
{
    /// <summary>
    /// Whether the <c>--nth</c> fields cover the whole line (no <c>--nth</c>, or a range such as <c>..</c>); fzf then
    /// styles no fields apart and lays the <c>nth</c> colour over the whole line only when it holds <c>regular</c>.
    /// </summary>
    public bool NthCoversWholeLine { get; init; } = true;

    /// <summary>The columns at the right of the area the list leaves alone for the scroll bar or a border, 0 or 1 (fzf's <c>barCol</c>).</summary>
    public int ScrollbarColumns { get; init; }
}
