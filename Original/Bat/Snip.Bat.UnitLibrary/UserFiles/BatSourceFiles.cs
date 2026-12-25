namespace Snip.Bat.UserFiles;

/// <summary>The files found in a directory and those below it.</summary>
/// <param name="Directory">The directory.</param>
/// <param name="Exists">Whether it exists; a file of that name counts, and holds nothing.</param>
/// <param name="Paths">The files, in the order they were found, a folder's own in the place of the folder; empty with an error.</param>
/// <param name="Error">What stopped the search, or <see langword="null"/>.</param>
internal sealed record BatSourceFiles(string Directory, bool Exists, IReadOnlyList<string> Paths, string? Error);
