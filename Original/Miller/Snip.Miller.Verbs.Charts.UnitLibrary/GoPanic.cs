namespace Snip.Miller.Verbs.Charts;

/// <summary>
/// The stops where Go panics in mlr, exit 2: the panic's first line, without Go's goroutine trace, which differs on
/// every run (ADR-0124, ADR-0262).
/// </summary>
internal static class GoPanic
{
    /// <summary>Makes the stop where mlr makes a slice of a negative length.</summary>
    /// <returns>The exception to throw.</returns>
    public static VerbStoppedException SliceLength() => Of("runtime error: makeslice: len out of range");

    /// <summary>Makes the stop where mlr repeats a text a negative number of times.</summary>
    /// <returns>The exception to throw.</returns>
    public static VerbStoppedException NegativeRepeat() => Of("strings: negative Repeat count");

    /// <summary>Makes the stop where mlr indexes outside a slice; Go leaves the length out for a negative index.</summary>
    /// <param name="index">The index.</param>
    /// <param name="length">The slice's length.</param>
    /// <returns>The exception to throw.</returns>
    public static VerbStoppedException IndexOutOfRange(long index, long length) =>
        Of($"runtime error: index out of range [{index}]" + (index < 0 ? string.Empty : $" with length {length}"));

    private static VerbStoppedException Of(string message) => new($"panic: {message}\n") { ExitCode = 2 };
}
