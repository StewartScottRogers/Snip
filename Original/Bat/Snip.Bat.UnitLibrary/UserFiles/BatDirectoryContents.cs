namespace Snip.Bat.UserFiles;

/// <summary>What listing a directory gave.</summary>
/// <param name="Entries">The entries, in no particular order; empty with an error.</param>
/// <param name="Error">The operating system's error text, or <see langword="null"/>.</param>
internal sealed record BatDirectoryContents(IReadOnlyList<BatDirectoryEntry> Entries, string? Error);
