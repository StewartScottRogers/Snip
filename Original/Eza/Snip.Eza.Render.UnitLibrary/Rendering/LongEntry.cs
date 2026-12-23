using Snip.Eza.Render.Grid;

namespace Snip.Eza.Render.Rendering;

/// <summary>One entry of the long view with its name cell as the caller drew it.</summary>
/// <param name="Entry">The entry the columns are read from.</param>
/// <param name="Name">The name cell as the long table prints it; the grid-details view draws its own, without a link's target.</param>
public sealed record LongEntry(ListedEntry Entry, GridCell Name)
{
    /// <summary>Gets the lines printed below the entry, starting where its name does; the grid-details view leaves them out.</summary>
    public IReadOnlyList<GridCell> LinesBelow { get; init; } = [];
}
