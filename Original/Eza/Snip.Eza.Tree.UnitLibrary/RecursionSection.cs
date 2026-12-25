using Snip.Eza.Sorting;

namespace Snip.Eza.Tree;

/// <summary>One directory's listing in eza's <c>--recurse</c> view.</summary>
/// <param name="DirectoryPath">The directory's path: the argument as given, joined with each name below it.</param>
/// <param name="Depth">The directory's depth: 0 for the argument, 1 for its entries.</param>
/// <param name="Entries">The directory's entries whose names are printed, filtered and sorted.</param>
public sealed record RecursionSection(string DirectoryPath, int Depth, IReadOnlyList<EzaEntry> Entries)
{
    /// <summary>Gets why the directory could not be read, or <see langword="null"/> when it was; then it has no entries.</summary>
    public Exception? ReadFailure { get; init; }
}
