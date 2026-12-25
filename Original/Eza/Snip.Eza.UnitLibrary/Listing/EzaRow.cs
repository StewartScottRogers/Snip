using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Rendering;

namespace Snip.Eza.Listing;

/// <summary>One printed entry and the details printed with it.</summary>
/// <param name="Entry">The entry; its name holds what eza prints before it, a tree's branches or a FILE's parent.</param>
internal sealed record EzaRow(ListedEntry Entry)
{
    /// <summary>Gets the entry's full path, which leads to it even where its name is not UTF-8 and so shown otherwise.</summary>
    public string FullPath { get; init; } = string.Empty;

    /// <summary>Gets the text after the name, unpainted: the file system mounted on the entry (<c>-M</c>), or empty.</summary>
    public string Suffix { get; init; } = string.Empty;

    /// <summary>Gets the lines printed below the entry: its extended attributes (<c>-@</c>).</summary>
    public IReadOnlyList<GridCell> LinesBelow { get; init; } = [];
}
