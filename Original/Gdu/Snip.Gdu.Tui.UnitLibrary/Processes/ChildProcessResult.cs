namespace Snip.Gdu.Tui.Processes;

/// <summary>How a child process went.</summary>
/// <param name="Failure">Go's text of what went wrong (<c>exit status 3</c>, or why it did not start), or <see langword="null"/>.</param>
/// <param name="ErrorOutput">What it wrote on standard error, where that was read.</param>
public sealed record ChildProcessResult(string? Failure, string ErrorOutput = "");
