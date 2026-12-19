namespace Snip.Miller.Verbs.Join;

/// <summary>
/// The seam to Miller's main flag table for the left file's input flags given after <c>join</c>
/// (<c>-i csv</c>, <c>--icsv</c>, <c>--ifs ;</c> and the rest): join takes any flag the main flag
/// table takes, as mlr 6.24.0 does, without referencing the options library (ADR-0075).
/// </summary>
public interface IJoinLeftFileFormat
{
    /// <summary>Tries the main flag table on the flag at <paramref name="index"/>.</summary>
    /// <param name="arguments">The whole command line.</param>
    /// <param name="index">The index of the flag.</param>
    /// <returns>How far the flag and its arguments reach, that no main flag has that name, or mlr's whole message for a bad one.</returns>
    JoinLeftFileFlag TakeFlag(IReadOnlyList<string> arguments, int index);

    /// <summary>Checks the left file's input options once every flag is taken, as Go's <c>FinalizeReaderOptions</c> does.</summary>
    /// <param name="leftFileFormatFlags">The flags taken, in order, each with its arguments.</param>
    /// <returns>The error without any prefix, such as <c>unrecognized input format "bogus"</c>, or <see langword="null"/> when they are good.</returns>
    string? CheckFlags(IReadOnlyList<string> leftFileFormatFlags);
}
