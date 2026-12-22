using System.Text;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.List;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>
/// The lines of one result that fit in the rows left, as fzf 0.76.0's <c>printHighlighted</c> picks them: the first ones,
/// or the last ones when the default layout cuts a result off at the top of the screen (never the current one).
/// </summary>
/// <param name="Lines">The lines drawn, from the top.</param>
/// <param name="Overflows">Whether the result has more lines than are drawn.</param>
/// <param name="IsTopCut">Whether the lines left out are the first ones.</param>
/// <param name="StartsContinued">Whether the first line drawn continues a wrapped line that is left out.</param>
internal sealed record FzfVisibleLines(IReadOnlyList<FzfRuneRange> Lines, bool Overflows, bool IsTopCut, bool StartsContinued)
{
    /// <summary>The lines of <paramref name="runes"/> drawn for <paramref name="row"/>.</summary>
    public static FzfVisibleLines Of(Rune[] runes, FzfListRow row, FzfAdvancedListSettings settings)
    {
        int rows = settings.SpansLines ? row.Area.Rows - row.Line : 1;
        int wrapColumns = FzfItemLineCounter.WrapColumns(row.Area.Columns, row.View.ScrollbarColumns, settings);
        (IReadOnlyList<FzfRuneRange> lines, bool overflows) = FzfItemLines.Of(runes, wrapColumns, rows, settings);
        if (!overflows || row.IsCurrent || settings.List.Layout != FzfLayout.Default)
        {
            return new FzfVisibleLines(lines, overflows, false, false);
        }

        IReadOnlyList<FzfRuneRange> all = FzfItemLines.Of(runes, wrapColumns, int.MaxValue, settings).Lines;
        int skipped = all.Count - rows;
        return new FzfVisibleLines([.. all.Skip(skipped)], true, true, !FzfItemLines.EndsInLineFeed(runes, all[skipped - 1]));
    }

    /// <summary>The marker beside the line at <paramref name="index"/> of a selected result.</summary>
    public string MarkerAt(int index, FzfAdvancedListSettings settings)
    {
        if (index == 0 && !IsTopCut)
        {
            return IsLastOfResult(index) ? settings.List.Marker : settings.Markers.Top;
        }

        return IsLastOfResult(index) ? settings.Markers.Bottom : settings.Markers.Middle;
    }

    private bool IsLastOfResult(int index) => index == Lines.Count - 1 && (IsTopCut || !Overflows);
}
