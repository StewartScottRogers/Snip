namespace Snip.ProgramStart;

/// <summary>What Go's <c>os/exec</c> finds for a program: one of the two is <see langword="null"/>.</summary>
/// <param name="Path">The path to start.</param>
/// <param name="Failure">Go's words for why it starts nothing.</param>
public sealed record GoProgramLookup(string? Path, string? Failure);
