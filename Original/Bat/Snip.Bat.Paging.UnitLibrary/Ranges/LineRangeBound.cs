namespace Snip.Bat.Paging.Ranges;

/// <summary>
/// One end of a bat line range: an absolute line number, or a count of lines back from the last line
/// (<c>-3:</c> and <c>:-3</c>), as bat 0.27.0's <c>RangeBound</c>.
/// </summary>
/// <param name="Value">The line number, or the number of lines back from the last line.</param>
/// <param name="CountsFromEnd">Whether <paramref name="Value"/> counts back from the last line.</param>
public readonly record struct LineRangeBound(ulong Value, bool CountsFromEnd)
{
    /// <summary>A bound at absolute line <paramref name="line"/>.</summary>
    /// <param name="line">The line number, 1 for the first line.</param>
    /// <returns>The bound.</returns>
    public static LineRangeBound Absolute(ulong line) => new(line, false);

    /// <summary>A bound <paramref name="offset"/> lines back from the last line.</summary>
    /// <param name="offset">How many lines back from the last line; 0 is the last line.</param>
    /// <returns>The bound.</returns>
    public static LineRangeBound FromEnd(ulong offset) => new(offset, true);

    /// <summary>The line this bound names once the last line number is known.</summary>
    /// <param name="lastLine">The last line's number.</param>
    /// <returns>The absolute line number, never below 0.</returns>
    internal ulong Resolve(ulong lastLine) =>
        !CountsFromEnd ? Value : lastLine > Value ? lastLine - Value : 0;
}
