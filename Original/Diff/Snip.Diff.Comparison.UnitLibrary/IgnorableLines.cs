namespace Snip.Diff.Comparison;

/// <summary>
/// The lines whose change alone is not a difference: with <c>-B</c> an empty one, and one an expression of <c>-I</c> matches. A run
/// of changes is ignorable when every line it deletes and adds is one of them.
/// </summary>
/// <param name="blank">Whether empty lines are ignorable, as <c>-B</c>.</param>
/// <param name="key">What of a line is compared: a line of white space is empty when that is ignored.</param>
/// <param name="patterns">The expressions of <c>-I</c>.</param>
public sealed class IgnorableLines(bool blank, LineKey key, IReadOnlyList<LinePattern> patterns)
{
    /// <summary>Marks the runs that are ignorable.</summary>
    /// <param name="runs">The changed runs.</param>
    /// <param name="old">The first file's lines.</param>
    /// <param name="new">The second file's lines.</param>
    /// <param name="cancellation">Stops the marking.</param>
    /// <returns>The same runs, each saying whether it is ignorable.</returns>
    public IReadOnlyList<ChangedRun> Mark(IReadOnlyList<ChangedRun> runs, LineSet old, LineSet @new, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(runs);
        ArgumentNullException.ThrowIfNull(old);
        ArgumentNullException.ThrowIfNull(@new);
        if (!blank && patterns.Count == 0)
        {
            return runs;
        }

        return
        [
            .. runs.Select(run => run with
            {
                Ignorable = AllIgnorable(old, run.OldStart, run.OldEnd, cancellation)
                    && AllIgnorable(@new, run.NewStart, run.NewEnd, cancellation),
            }),
        ];
    }

    private bool AllIgnorable(LineSet lines, int start, int end, CancellationToken cancellation)
    {
        for (int index = start; index < end; index++)
        {
            cancellation.ThrowIfCancellationRequested();
            if (!Holds(lines[index]))
            {
                return false;
            }
        }

        return true;
    }

    private bool Holds(ReadOnlyMemory<byte> line) =>
        (blank && key.Of(line).Span.TrimEnd((byte)'\n').IsEmpty) || patterns.Any(pattern => pattern.Matches(line.Span));
}
