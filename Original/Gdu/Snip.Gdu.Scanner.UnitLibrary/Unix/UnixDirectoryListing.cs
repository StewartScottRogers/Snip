namespace Snip.Gdu.Scanner.Unix;

/// <summary>What reading a directory on Linux or macOS gave.</summary>
/// <param name="Entries">The entries read, in the order the system gives them, without <c>.</c> and <c>..</c>.</param>
/// <param name="Failure">Why the directory could not be opened or read to its end, in Go's words, or <see langword="null"/>.</param>
internal sealed record UnixDirectoryListing(IReadOnlyList<UnixDirectoryEntry> Entries, string? Failure);
