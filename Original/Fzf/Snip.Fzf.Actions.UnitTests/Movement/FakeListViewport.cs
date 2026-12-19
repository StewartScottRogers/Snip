namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// A list window of a fixed height in which every entry takes one line plus <c>--gap</c> lines; with a gap the list
/// is in multi-line mode, as fzf's <c>canSpanMultiLines</c> is under <c>--gap</c>. Counts what it was asked to measure.
/// </summary>
internal sealed class FakeListViewport(int maxItems, int gap = 0) : IFzfListViewport
{
    public int MaxItems { get; } = maxItems;

    public int Offset { get; set; }

    public int Gap { get; } = gap;

    public bool CanSpanMultiLines => Gap > 0 || ExtraLines.Count > 0;

    /// <summary>Lines an entry takes beyond its first, by position (a multi-line item).</summary>
    public Dictionary<int, int> ExtraLines { get; } = [];

    public FzfItemLines MeasureItem(int position, int atMost)
    {
        int lines = 1 + ExtraLines.GetValueOrDefault(position) + Gap;
        return new FzfItemLines(lines, lines > atMost);
    }
}
