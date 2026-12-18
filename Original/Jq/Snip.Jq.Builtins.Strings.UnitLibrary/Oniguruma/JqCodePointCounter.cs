namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// Turns UTF-16 positions in one string into the code point offsets jq reports, counting on from the last position
/// asked for when the next one lies after it.
/// </summary>
/// <param name="text">The string.</param>
internal sealed class JqCodePointCounter(string text)
{
    private int countedTo;
    private int count;

    /// <summary>Gets the number of code points before a position.</summary>
    /// <param name="position">The position, in UTF-16 code units, at the start of a code point.</param>
    /// <returns>The code point offset.</returns>
    public int Before(int position)
    {
        if (position < countedTo)
        {
            countedTo = 0;
            count = 0;
        }

        count += Length(text.AsSpan(countedTo, position - countedTo));
        countedTo = position;
        return count;
    }

    /// <summary>Gets the number of code points in a text.</summary>
    /// <param name="span">The text.</param>
    /// <returns>Its length in code points.</returns>
    public static int Length(ReadOnlySpan<char> span)
    {
        int length = 0;
        foreach (char unit in span)
        {
            length += char.IsLowSurrogate(unit) ? 0 : 1;
        }

        return length;
    }
}
