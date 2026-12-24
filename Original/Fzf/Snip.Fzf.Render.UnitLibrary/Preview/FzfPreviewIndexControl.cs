using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Fzf.Terminal.Ansi;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// Splits a preview line at each IND (<c>ESC D</c>), which moves a terminal's cursor down a line and keeps its column:
/// fzf 0.76.0's <c>splitOnIND</c> (<c>src/terminal.go</c>, MIT). Programs that draw at an indent, such as chafa, end their rows so.
/// </summary>
public static class FzfPreviewIndexControl
{
    private const string Index = "\u001bD";

    private static readonly Regex CursorBack = new(@"\x1b\[([0-9]*)D\z", RegexOptions.CultureInvariant);

    /// <summary>The lines <paramref name="line"/> makes, each further one starting with spaces up to the column the cursor kept.</summary>
    /// <param name="line">A line of a preview command's output, its line end included.</param>
    /// <param name="tabstop">The columns between tab stops (<c>--tabstop</c>).</param>
    /// <returns>The lines; the line itself when it has no IND.</returns>
    public static IReadOnlyList<string> Split(string line, int tabstop)
    {
        ArgumentNullException.ThrowIfNull(line);
        string[] rows = line.Split(Index);
        int column = 0;
        for (int row = 0; row < rows.Length - 1; row++)
        {
            string text = rows[row];
            rows[row] = new string(' ', column) + text + "\n";
            string drawn = FzfAnsiEscapes.Strip(FzfPreviewPassThroughs.Extract(text).Text);
            column = Math.Max(0, FzfPreviewTabs.Expand(drawn, column, tabstop).EndColumn - ColumnsBack(text));
        }

        rows[^1] = new string(' ', column) + rows[^1];
        return rows;
    }

    /// <summary>The columns a cursor-back sequence at the end of <paramref name="text"/> moves: one without a number, none without the sequence.</summary>
    private static int ColumnsBack(string text)
    {
        Match back = CursorBack.Match(text);
        if (!back.Success)
        {
            return 0;
        }

        string columns = back.Groups[1].Value;
        return columns.Length == 0 ? 1 : (int)Math.Min(int.MaxValue, double.Parse(columns, CultureInfo.InvariantCulture));
    }
}
