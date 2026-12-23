using Snip.Eza.Sorting;

namespace Snip.Eza.Tree;

/// <summary>One line of eza's <c>--tree</c> view: an entry and the branches drawn before its name.</summary>
/// <param name="Entry">The entry.</param>
/// <param name="Path">The entry's path: the argument as given for the root, joined with each name below it.</param>
/// <param name="Depth">The entry's depth: 0 for the argument, 1 for its entries.</param>
/// <param name="Branches">The branch glyphs before the name, such as <c>│   ├── </c>; empty for the root line.</param>
public sealed record TreeLine(EzaEntry Entry, string Path, int Depth, string Branches)
{
    /// <summary>
    /// Gets why the entry, a directory, could not be read, or <see langword="null"/> when it was or is not walked into. eza draws
    /// the failure as the directory's only child.
    /// </summary>
    public Exception? ReadFailure { get; init; }
}
