namespace Snip.Miller.Records;

/// <summary>
/// The length of a text that joins the texts of several values, worked out before any of them is joined: each may be short
/// enough for a .NET string while together they are not (ADR-0265).
/// </summary>
public static class MillerJoinedText
{
    /// <summary>Adds up the length of texts joined with a separator.</summary>
    /// <param name="partLengths">The length of each text.</param>
    /// <param name="separatorLength">The length of the separator put between two of them.</param>
    /// <returns>The length of the joined text.</returns>
    public static long LengthOf(IEnumerable<long> partLengths, int separatorLength)
    {
        ArgumentNullException.ThrowIfNull(partLengths);
        return partLengths.Aggregate(-(long)separatorLength, (total, part) => total + separatorLength + part, total => Math.Max(0, total));
    }

    /// <summary>Stops the run when a joined text would be longer than a .NET string can be.</summary>
    /// <param name="length">How many characters the text would have.</param>
    /// <exception cref="MillerTextTooLongException">No .NET string holds that many.</exception>
    public static void ThrowIfTooLong(long length)
    {
        if (length > MillerValueString.LongestText)
        {
            throw MillerTextTooLongException.OfJoinedText(length);
        }
    }
}
