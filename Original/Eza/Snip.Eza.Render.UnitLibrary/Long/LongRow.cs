using Snip.Eza.Render.Grid;

namespace Snip.Eza.Render.Long;

/// <summary>One entry of the long view: its cells, one per column, and its name.</summary>
/// <param name="Cells">The cells, styled, in the order of the listing's columns.</param>
/// <param name="Name">The file name cell, styled, which follows the cells.</param>
public sealed record LongRow(IReadOnlyList<GridCell> Cells, GridCell Name)
{
    /// <summary>Gets the lines printed below the row, each indented to where the name starts.</summary>
    public IReadOnlyList<GridCell> LinesBelow { get; init; } = [];
}
