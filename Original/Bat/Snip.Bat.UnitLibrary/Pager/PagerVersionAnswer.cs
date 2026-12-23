namespace Snip.Bat.Pager;

/// <summary>What a pager answered to <c>--version</c>.</summary>
/// <param name="ExitCode">Its exit code.</param>
/// <param name="Output">Its standard output.</param>
/// <param name="Error">Its standard error.</param>
internal sealed record PagerVersionAnswer(int ExitCode, string Output, string Error)
{
    /// <summary>Gets a value indicating whether it exited with 0.</summary>
    public bool Succeeded => ExitCode == 0;
}
