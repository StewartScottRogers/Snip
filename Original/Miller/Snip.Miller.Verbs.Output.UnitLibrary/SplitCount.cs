namespace Snip.Miller.Verbs.Output;

/// <summary>The number <c>split</c> divides by.</summary>
internal static class SplitCount
{
    /// <summary>Gives the count back, or stops as mlr does on the first record when it is zero.</summary>
    /// <param name="count">The value of <c>-n</c> or <c>-m</c>.</param>
    /// <returns>The count.</returns>
    /// <exception cref="OutputVerbStoppedException">The count is zero: Go's panic, exit 2, without its goroutine trace (ADR-0124).</exception>
    public static long NotZero(long count) =>
        count != 0 ? count : throw new OutputVerbStoppedException("panic: runtime error: integer divide by zero\n") { ExitCode = 2 };
}
