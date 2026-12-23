namespace Snip.Gdu.Tui.Listing;

/// <summary>How the footer's columns are shared between the filters' input lines and the totals after them.</summary>
internal static class FooterLayout
{
    // Each input line has one part and the totals have five, as in gdu's tview Flex.
    private const int TotalsParts = 5;

    /// <summary>The widths of the input lines, from the left; the totals have the columns that remain.</summary>
    /// <param name="columns">The footer's width.</param>
    /// <param name="count">How many input lines there are.</param>
    public static IReadOnlyList<int> InputWidths(int columns, int count)
    {
        List<int> widths = [];
        for (int left = count; left > 0; left--)
        {
            int width = columns / (left + TotalsParts);
            widths.Add(width);
            columns -= width;
        }

        return widths;
    }
}
