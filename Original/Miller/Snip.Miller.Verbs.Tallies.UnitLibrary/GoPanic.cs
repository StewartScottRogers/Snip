namespace Snip.Miller.Verbs.Tallies;

/// <summary>
/// The stops where Go panics in mlr on a record, exit 2: the panic's first line, without Go's goroutine trace, which
/// differs on every run (ADR-0124, ADR-0262).
/// </summary>
internal static class GoPanic
{
    /// <summary>Makes the stop where mlr writes to a map it did not make.</summary>
    /// <returns>The exception to throw.</returns>
    public static VerbStoppedException NilMap() => Of("assignment to entry in nil map");

    /// <summary>Makes the stop where mlr follows a nil pointer.</summary>
    /// <returns>The exception to throw.</returns>
    public static VerbStoppedException NilPointer() => Of("runtime error: invalid memory address or nil pointer dereference");

    private static VerbStoppedException Of(string message) => new($"panic: {message}\n") { ExitCode = 2 };
}
