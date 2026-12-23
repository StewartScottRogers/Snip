namespace Snip.Miller.Verbs.Contracts;

/// <summary>What reading a file a verb's flag names gave: its text, or Go's error for it.</summary>
/// <param name="Contents">The file's text, or <see langword="null"/> when it could not be read.</param>
/// <param name="ErrorText">Why it could not be read, in Go's words for the platform (<c>open x: no such file or directory</c>), or <see langword="null"/> when it was.</param>
public sealed record VerbTextFile(string? Contents, string? ErrorText);
