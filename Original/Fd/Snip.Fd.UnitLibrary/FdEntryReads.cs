namespace Snip.Fd;

/// <summary>What a search needs read from the disk about each entry, and whether of a link or of its target.</summary>
/// <param name="Details">Whether the filters need to know whether an entry is executable or empty.</param>
/// <param name="LastWriteTime">Whether the filters need to know when an entry was last modified.</param>
/// <param name="LinkTargets">Whether a link the walk followed is described as its target (<c>-L</c>).</param>
/// <param name="SearchedPath">Whether the patterns are matched against an entry's whole path (<c>-p</c>).</param>
/// <param name="WorkingDirectory">The full path relative entries start from.</param>
internal sealed record FdEntryReads(bool Details, bool LastWriteTime, bool LinkTargets, bool SearchedPath, string WorkingDirectory);
