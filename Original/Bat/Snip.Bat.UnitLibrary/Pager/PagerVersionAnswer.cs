namespace Snip.Bat.Pager;

/// <summary>What a pager answered to <c>--version</c>.</summary>
/// <param name="Succeeded">Whether it exited with 0.</param>
/// <param name="Output">Its standard output.</param>
/// <param name="Error">Its standard error.</param>
internal sealed record PagerVersionAnswer(bool Succeeded, string Output, string Error);
