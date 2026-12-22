using Snip.Fzf.Render.List;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>How many list lines results take, as fzf 0.76.0 counts them to scroll and to size the scroll bar (<c>src/terminal.go</c>, MIT).</summary>
public static class FzfItemLineCounter
{
    /// <summary><c>numItemLines</c>: the lines one result takes, its gap included, and whether they are more than <paramref name="atMost"/>.</summary>
    /// <param name="text">The result's shown text.</param>
    /// <param name="atMost">The most text lines to count.</param>
    /// <param name="wrapColumns">The columns a wrapped line has (<see cref="WrapColumns"/>).</param>
    /// <param name="settings">The list options.</param>
    /// <returns>The lines.</returns>
    public static (int Lines, bool Overflows) Of(string text, int atMost, int wrapColumns, FzfAdvancedListSettings settings)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(settings);
        (IReadOnlyList<FzfRuneRange> lines, bool overflows) = FzfItemLines.Of([.. text.EnumerateRunes()], wrapColumns, atMost, settings);
        int count = lines.Count + settings.Gap;
        return (count, overflows || count > atMost);
    }

    /// <summary>
    /// <c>avgNumLines</c>: the lines a result takes on average, over as many results as the list has rows, from the scroll
    /// offset or near the end; always 1 when results take one line of text each, whatever the gap.
    /// </summary>
    /// <param name="textAt">Gives a result's shown text by its index among all results.</param>
    /// <param name="total">How many results there are.</param>
    /// <param name="scrollOffset">The scroll offset.</param>
    /// <param name="rows">The list's rows.</param>
    /// <param name="wrapColumns">The columns a wrapped line has.</param>
    /// <param name="settings">The list options.</param>
    /// <returns>The average, rounded down.</returns>
    public static int Average(Func<int, string> textAt, int total, int scrollOffset, int rows, int wrapColumns, FzfAdvancedListSettings settings)
    {
        ArgumentNullException.ThrowIfNull(textAt);
        ArgumentNullException.ThrowIfNull(settings);
        int first = Math.Max(0, Math.Min(scrollOffset, total - rows - 1));
        int count = Math.Min(rows, total - first);
        if ((!settings.Wrap && !settings.MultiLine) || count <= 0)
        {
            return 1;
        }

        return Enumerable.Range(first, count).Sum(index => Of(textAt(index), rows, wrapColumns, settings).Lines) / count;
    }

    /// <summary><c>wrapCols</c>: the columns a line of text has, at least 1.</summary>
    /// <param name="columns">The list's columns, the scroll bar's included.</param>
    /// <param name="scrollbarColumns">The columns at the right kept free, 0 or 1.</param>
    /// <param name="settings">The list options.</param>
    /// <returns>The columns.</returns>
    public static int WrapColumns(int columns, int scrollbarColumns, FzfAdvancedListSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return Math.Max(columns - settings.SignColumns - scrollbarColumns, 1);
    }
}
