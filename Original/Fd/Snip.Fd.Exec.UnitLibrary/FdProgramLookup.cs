namespace Snip.Fd.Exec;

/// <summary>What fd finds for a command's program: one of the two is <see langword="null"/>.</summary>
/// <param name="Path">The file to start.</param>
/// <param name="Failure">Why fd starts nothing.</param>
internal sealed record FdProgramLookup(string? Path, FdCommandOutcome? Failure);
