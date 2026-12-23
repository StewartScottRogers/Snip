namespace Snip.Miller.Verbs.Sampling;

/// <summary>Makes the stop of a run where mlr 6.24.0 panics on a record: the panic's first line without Go's goroutine trace (ADR-0124), exit 2.</summary>
internal static class GoPanic
{
    /// <summary>Makes the stop.</summary>
    /// <param name="runtimeError">Go's runtime error, such as <c>integer divide by zero</c>.</param>
    /// <returns>The exception to throw.</returns>
    public static VerbStoppedException Of(string runtimeError) => new($"panic: runtime error: {runtimeError}\n") { ExitCode = 2 };
}
