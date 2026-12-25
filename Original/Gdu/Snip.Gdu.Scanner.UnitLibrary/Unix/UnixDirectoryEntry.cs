using Snip.UnixPaths;

namespace Snip.Gdu.Scanner.Unix;

/// <summary>One entry of a directory on Linux or macOS.</summary>
/// <param name="Name">Its name, as <see cref="PathBytes"/> reads it.</param>
/// <param name="TypeBits">Its type as the directory tells it, in the bits <c>st_mode</c> holds a type in; 0 when the directory does not tell.</param>
/// <param name="Status">Its <c>lstat</c>, or <see langword="null"/> when the system refuses it.</param>
/// <param name="Refusal">The system's reason to refuse it, in Go's words, or <see langword="null"/>.</param>
internal sealed record UnixDirectoryEntry(string Name, uint TypeBits, UnixFileStatus? Status, string? Refusal = null);
