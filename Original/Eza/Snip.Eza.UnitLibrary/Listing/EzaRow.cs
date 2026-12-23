using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Rendering;

namespace Snip.Eza.Listing;

/// <summary>One printed entry: the entry, and what eza prints before its name - a tree's branches or a FILE's parent.</summary>
/// <param name="Entry">The entry.</param>
/// <param name="Prefix">The text before the name, empty for none.</param>
/// <param name="PrefixKey">The theme key the prefix is painted in: <c>xx</c> for branches, <c>lp</c> for a parent path.</param>
internal sealed record EzaRow(ListedEntry Entry, string Prefix, string PrefixKey)
{
    /// <summary>Gets the text after the name, unpainted: the file system mounted on the entry (<c>-M</c>), or empty.</summary>
    public string Suffix { get; init; } = string.Empty;

    /// <summary>Gets the lines printed below the entry: its extended attributes (<c>-@</c>).</summary>
    public IReadOnlyList<GridCell> LinesBelow { get; init; } = [];

    /// <summary>Returns the prefix's style.</summary>
    /// <param name="theme">The theme, or <see langword="null"/> when colours are off.</param>
    /// <returns>The style.</returns>
    public AnsiStyle PrefixStyle(EzaTheme? theme) => theme?[PrefixKey] ?? AnsiStyle.Plain;
}
