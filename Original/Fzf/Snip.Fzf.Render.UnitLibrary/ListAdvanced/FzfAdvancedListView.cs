namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>Exactly what the list shows: the results from the scroll offset on, which one holds the cursor, and where they lie among all results.</summary>
/// <param name="Items">The visible results, the first one at the scroll offset; those past the last row are not drawn.</param>
/// <param name="CurrentIndex">The index in <paramref name="Items"/> of the result the cursor is on, or -1 when it is on none of them.</param>
public sealed record FzfAdvancedListView(IReadOnlyList<FzfAdvancedListItem> Items, int CurrentIndex)
{
    /// <summary>Whether the <c>--nth</c> fields cover the whole line, as <see cref="List.FzfListView.NthCoversWholeLine"/>.</summary>
    public bool NthCoversWholeLine { get; init; } = true;

    /// <summary>Whether a border or the preview stands at the list's right, which keeps its last column free without a scroll bar.</summary>
    public bool HasRightNeighbour { get; init; }

    /// <summary>How many results there are, for the scroll bar; 0 draws none.</summary>
    public int TotalResults { get; init; }

    /// <summary>The scroll offset: how many results lie before the first visible one.</summary>
    public int ScrollOffset { get; init; }

    /// <summary>The lines a result takes on average (<see cref="FzfItemLineCounter.Average"/>), for the scroll bar.</summary>
    public int AverageLines { get; init; } = 1;

    /// <summary>Whether fzf waits for a jump label, so the labels are shown in place of the pointer.</summary>
    public bool IsJumping { get; init; }
}
