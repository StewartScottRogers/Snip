using System.Text.RegularExpressions;

namespace Snip.Gdu;

/// <summary>What a terminal shows after the text the UI wrote to it.</summary>
internal static partial class ShownScreen
{
    // gdu draws the selected row on green.
    private const string SelectedBackground = ";42";

    /// <summary>The text of the selected row, without the spaces around it; empty when none is.</summary>
    /// <param name="written">Everything written so far.</param>
    public static string SelectedRow(string written)
    {
        SortedDictionary<(int Row, int Column), (string Text, bool IsSelected)> cells = [];
        (int Row, int Column) cursor = (1, 1);
        bool isSelected = false;
        foreach (Match part in Parts().Matches(written))
        {
            if (part.Groups["row"].Success)
            {
                cursor = (int.Parse(part.Groups["row"].ValueSpan), int.Parse(part.Groups["column"].ValueSpan));
            }
            else if (part.Groups["style"].Success)
            {
                isSelected = (part.Groups["style"].Value + ";").Contains(SelectedBackground + ";", StringComparison.Ordinal);
            }
            else if (part.Value == "\e[2J")
            {
                cells.Clear();
            }
            else if (part.Value[0] != '\e')
            {
                cells[cursor] = (part.Value, isSelected);
                cursor.Column++;
            }
        }

        return string.Concat(cells.Values.Where(cell => cell.IsSelected).Select(cell => cell.Text)).Trim();
    }

    [GeneratedRegex(@"\e\[(?<row>\d+);(?<column>\d+)H|\e\[(?<style>[\d;]*)m|\e\[[?\d;]*[A-Za-z]|[^\e]", RegexOptions.Singleline)]
    private static partial Regex Parts();
}
