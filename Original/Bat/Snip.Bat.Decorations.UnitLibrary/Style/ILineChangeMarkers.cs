namespace Snip.Bat.Decorations.Style;

/// <summary>
/// The Git change marker of each line of one input, for the <c>changes</c> column. The Changes part fills it;
/// without it the column is left out, as bat leaves it out for a file Git does not track.
/// </summary>
public interface ILineChangeMarkers
{
    /// <summary>
    /// Returns the one-column marker for a line.
    /// </summary>
    /// <param name="lineNumber">The line's number in the input, from 1.</param>
    /// <returns>The marker text, one column wide (a space when the line is unchanged).</returns>
    string MarkerFor(int lineNumber);
}
