using Snip.Eza.Render.Grid;

namespace Snip.Eza.Code;

/// <summary>One entry's <c>--loc</c> cells, painted.</summary>
/// <param name="Language">The language.</param>
/// <param name="Lines">The number of code lines.</param>
/// <param name="Percent">The entry's share of the code.</param>
public sealed record CodeCells(GridCell Language, GridCell Lines, GridCell Percent);
