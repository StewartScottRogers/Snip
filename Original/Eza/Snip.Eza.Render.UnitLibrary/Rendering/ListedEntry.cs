using Snip.Eza.Metadata;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names;

namespace Snip.Eza.Render.Rendering;

/// <summary>One entry to list: its name and the metadata its long view columns are read from.</summary>
/// <param name="Name">The name, its kind and paths.</param>
/// <param name="Metadata">The metadata read for the entry.</param>
public sealed record ListedEntry(EntryName Name, EntryMetadata Metadata)
{
    /// <summary>Gets the <c>-Z</c>/<c>--context</c> cell's text, printed uncoloured; <c>?</c> when the caller has none.</summary>
    public string SecurityContext { get; init; } = "?";

    /// <summary>Gets the <c>--loc</c> language cell, already painted by the Code part; empty when the caller has none.</summary>
    public GridCell Language { get; init; } = new(string.Empty, 0);

    /// <summary>Gets the <c>--loc</c> code lines cell, already painted by the Code part; empty when the caller has none.</summary>
    public GridCell CodeLines { get; init; } = new(string.Empty, 0);

    /// <summary>Gets the <c>--loc</c> code share cell, already painted by the Code part; empty when the caller has none.</summary>
    public GridCell CodePercent { get; init; } = new(string.Empty, 0);

    /// <summary>Gets the <c>--git</c> cell, already painted by the Git part; empty when the caller has none.</summary>
    public GridCell GitStatus { get; init; } = new(string.Empty, 0);

    /// <summary>Gets the <c>--git-repos</c> cell, already painted by the Git part; empty when the caller has none.</summary>
    public GridCell GitRepository { get; init; } = new(string.Empty, 0);
}
