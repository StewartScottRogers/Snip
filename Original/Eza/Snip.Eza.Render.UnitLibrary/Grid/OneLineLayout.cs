using System.Text;

namespace Snip.Eza.Render.Grid;

/// <summary>eza's <c>-1</c>/<c>--oneline</c> layout, also its layout when no width is known.</summary>
public static class OneLineLayout
{
    /// <summary>Writes each cell on a line of its own, each line ended by a line feed.</summary>
    /// <param name="cells">The cells in the order they are listed.</param>
    /// <returns>The layout's text; empty when there are no cells.</returns>
    public static string Render(IReadOnlyList<GridCell> cells)
    {
        StringBuilder text = new();
        foreach (GridCell cell in cells)
        {
            text.Append(cell.Text).Append('\n');
        }

        return text.ToString();
    }
}
