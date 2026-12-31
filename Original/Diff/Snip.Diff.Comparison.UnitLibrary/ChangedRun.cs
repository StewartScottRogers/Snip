namespace Snip.Diff.Comparison;

/// <summary>Lines of the first file replaced by lines of the second; either count may be 0, never both.</summary>
/// <param name="OldStart">The first deleted line, from 0, or the line of the first file the added lines go before.</param>
/// <param name="OldCount">How many lines are deleted.</param>
/// <param name="NewStart">The first added line, from 0, or the line of the second file the deleted lines went before.</param>
/// <param name="NewCount">How many lines are added.</param>
public readonly record struct ChangedRun(int OldStart, int OldCount, int NewStart, int NewCount)
{
    /// <summary>Gets the line of the first file after the run.</summary>
    public int OldEnd => OldStart + OldCount;

    /// <summary>Gets the line of the second file after the run.</summary>
    public int NewEnd => NewStart + NewCount;

    /// <summary>Gets a value indicating whether the change alone is not a difference, as <c>-B</c> and <c>-I</c> say.</summary>
    public bool Ignorable { get; init; }
}
