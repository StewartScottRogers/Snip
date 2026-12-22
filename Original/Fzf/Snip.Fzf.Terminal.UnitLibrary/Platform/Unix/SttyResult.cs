namespace Snip.Fzf.Terminal.Platform.Unix;

/// <summary>How a run of <c>stty</c> ended.</summary>
/// <param name="ExitCode">Its exit code.</param>
/// <param name="Output">What it wrote to standard output.</param>
/// <param name="Error">What it wrote to standard error.</param>
internal sealed record SttyResult(int ExitCode, string Output, string Error);
