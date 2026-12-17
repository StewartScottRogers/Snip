namespace Snip.Bat.Decorations.Style;

/// <summary>
/// The numbers <c>-b</c> (<c>--number-nonblank</c>) shows: each line that is not empty counts, an empty line
/// gets no number. A line of only whitespace is not empty.
/// </summary>
public sealed class NonblankLineNumbers
{
    private int count;

    /// <summary>
    /// Counts the next line of the input, whether or not it is printed.
    /// </summary>
    /// <param name="line">The line, with or without its line terminator.</param>
    /// <returns>The number to show, or <see langword="null"/> for an empty line.</returns>
    public int? Next(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (line.TrimEnd('\r', '\n').Length == 0)
        {
            return null;
        }

        count++;
        return count;
    }
}
