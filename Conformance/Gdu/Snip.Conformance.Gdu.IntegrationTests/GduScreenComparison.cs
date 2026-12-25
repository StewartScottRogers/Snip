using System.Globalization;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Compares a screen of gdu's terminal UI with one of <c>snip disk</c>: every character, its colours and weight, and the background of
/// blank cells, apart from the known differences each method here names (ADR-0310).
/// </summary>
internal static class GduScreenComparison
{
    // What the help of snip disk writes after a key it has not ported (ADR-0196).
    private const string NotPortedMark = " (not ported)";

    private const int ShownCellLimit = 20;
    private const int PathRow = 1;
    private const string PathStart = " --- ";
    private const string PathEnd = " ---";

    /// <summary>Describes the cells that look different.</summary>
    /// <param name="upstream">gdu's screen.</param>
    /// <param name="snip">snip's screen.</param>
    /// <returns>The first cells and both screens, or the empty string when they look the same.</returns>
    public static string DescribeDifferences(ScreenFrame upstream, ScreenFrame snip)
    {
        if (upstream.Size != snip.Size)
        {
            return $"gdu's terminal is {upstream.Size} and snip's {snip.Size}.";
        }

        List<string> cells =
        [
            .. from row in Enumerable.Range(0, upstream.Size.Rows)
               let passedOver = KnownDifferencesIn(row, upstream.RowText(row), snip.RowText(row))
               from column in Enumerable.Range(0, upstream.Size.Columns)
               where !LookSame(upstream[row, column], snip[row, column], isPassedOver: passedOver.Contains(column))
               select string.Create(CultureInfo.InvariantCulture, $"  row {row}, column {column}: gdu {Describe(upstream[row, column])}, snip {Describe(snip[row, column])}"),
        ];
        return cells.Count == 0
            ? string.Empty
            : string.Create(CultureInfo.InvariantCulture, $"{cells.Count} cells differ:\n{string.Join('\n', cells.Take(ShownCellLimit))}\ngdu:\n{upstream}\nsnip:\n{snip}\n");
    }

    // The columns in which a known difference excuses other text. The background is compared in them too.
    private static HashSet<int> KnownDifferencesIn(int row, string upstream, string snip) =>
        row == PathRow && upstream != snip ? ColumnsAfterPathCutOff(upstream, snip) : ColumnsOfNotPortedMark(upstream, snip);

    // The mark the help of snip disk has after a key it has not ported, where gdu's has nothing or " (disabled)" (ADR-0196).
    private static HashSet<int> ColumnsOfNotPortedMark(string upstream, string snip)
    {
        int start = snip.IndexOf(NotPortedMark, StringComparison.Ordinal);
        return start >= 0 && upstream.Substring(start, NotPortedMark.Length).Trim() is "" or "(disabled)"
            ? [.. Enumerable.Range(start, NotPortedMark.Length)]
            : [];
    }

    // Both cut a path too long for the terminal after a place where a line may break, but not always the same one (BL-574).
    // How long the path is depends on the computer's temporary directory.
    private static HashSet<int> ColumnsAfterPathCutOff(string upstream, string snip)
    {
        string shorter = upstream.TrimEnd().Length < snip.TrimEnd().Length ? upstream.TrimEnd() : snip.TrimEnd();
        string longer = shorter == upstream.TrimEnd() ? snip.TrimEnd() : upstream.TrimEnd();
        return shorter.StartsWith(PathStart, StringComparison.Ordinal) && longer.StartsWith(shorter, StringComparison.Ordinal) && !longer.EndsWith(PathEnd, StringComparison.Ordinal)
            ? [.. Enumerable.Range(shorter.Length, upstream.Length - shorter.Length)]
            : [];
    }

    // The pseudo-console gives a blank cell whatever text colour and weight it wrote last, which nobody sees.
    private static bool LookSame(ScreenCell upstream, ScreenCell snip, bool isPassedOver) =>
        upstream.Style.Background == snip.Style.Background
        && (isPassedOver
            || (upstream.Grapheme == snip.Grapheme && (upstream.Grapheme == " " ? BlankStyleOf(upstream) == BlankStyleOf(snip) : upstream.Style == snip.Style)));

    private static CellAttributes BlankStyleOf(ScreenCell cell) =>
        cell.Style.Attributes & (CellAttributes.Underline | CellAttributes.Reverse | CellAttributes.Strikethrough);

    private static string Describe(ScreenCell cell) =>
        $"'{cell.Grapheme}' {Describe(cell.Style.Foreground)} on {Describe(cell.Style.Background)} {cell.Style.Attributes}";

    private static string Describe(TerminalColour colour) => string.Create(CultureInfo.InvariantCulture, $"{colour.Kind} {colour.Value:x}");
}
