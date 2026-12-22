namespace Snip.Gdu.Tui.Screen;

/// <summary>A rectangle of cells, which may lie partly outside the screen.</summary>
/// <param name="Row">Its first row.</param>
/// <param name="Column">Its first column.</param>
/// <param name="Rows">Its height.</param>
/// <param name="Columns">Its width.</param>
internal readonly record struct ScreenArea(int Row, int Column, int Rows, int Columns)
{
    /// <summary>The rectangle inside this one, <paramref name="margin"/> cells from each edge.</summary>
    /// <param name="margin">The cells left on each side.</param>
    public ScreenArea Inside(int margin) => new(Row + margin, Column + margin, Rows - (2 * margin), Columns - (2 * margin));
}
