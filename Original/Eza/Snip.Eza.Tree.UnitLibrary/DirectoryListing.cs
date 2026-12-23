using Snip.Eza.Sorting;

namespace Snip.Eza.Tree;

/// <summary>What a walk read of one directory.</summary>
/// <param name="Entries">The listed entries, filtered and sorted; none when the directory could not be read.</param>
/// <param name="ReadFailure">Why the directory could not be read, or <see langword="null"/> when it was.</param>
internal sealed record DirectoryListing(IReadOnlyList<EzaEntry> Entries, Exception? ReadFailure);
