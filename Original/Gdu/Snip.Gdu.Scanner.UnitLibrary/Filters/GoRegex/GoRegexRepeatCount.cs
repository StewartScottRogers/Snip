namespace Snip.Gdu.Scanner.Filters.GoRegex;

/// <summary>Go's <c>parseRepeat</c> and <c>parseInt</c>: a <c>{n}</c>, <c>{n,}</c> or <c>{n,m}</c> count.</summary>
internal static class GoRegexRepeatCount
{
    private const int Unbounded = -1;

    /// <summary>Reads a count at a <c>{</c>.</summary>
    /// <param name="text">The whole pattern.</param>
    /// <param name="position">The <c>{</c>'s index.</param>
    /// <param name="minimum">n, or -1 when a number is too big.</param>
    /// <param name="maximum">m; n for <c>{n}</c>; -1 for <c>{n,}</c>.</param>
    /// <param name="after">The index after the <c>}</c>.</param>
    /// <returns><see langword="false"/> when the text is not a count, so the <c>{</c> is a literal.</returns>
    public static bool TryParse(string text, int position, out int minimum, out int maximum, out int after)
    {
        maximum = Unbounded;
        after = position + 1;
        if (!TryParseNumber(text, ref after, out minimum))
        {
            return false;
        }

        if (!At(text, after, ','))
        {
            maximum = minimum;
        }
        else if (!TryParseMaximum(text, ref after, ref minimum, out maximum))
        {
            return false;
        }

        return CloseBrace(text, ref after);
    }

    private static bool TryParseMaximum(string text, ref int after, ref int minimum, out int maximum)
    {
        after++;
        maximum = Unbounded;
        if (At(text, after, '}'))
        {
            return true;
        }

        bool parsed = TryParseNumber(text, ref after, out maximum);
        minimum = maximum < 0 ? Unbounded : minimum;
        return parsed;
    }

    private static bool At(string text, int index, char character) => index < text.Length && text[index] == character;

    private static bool CloseBrace(string text, ref int after)
    {
        bool closed = At(text, after, '}');
        after += closed ? 1 : 0;
        return closed;
    }

    private static bool IsDigitAt(string text, int index) => index < text.Length && char.IsAsciiDigit(text[index]);

    private static bool TryParseNumber(string text, ref int index, out int number)
    {
        number = 0;
        int start = index;
        if (!IsDigitAt(text, index) || (text[index] == '0' && IsDigitAt(text, index + 1)))
        {
            return false;
        }

        while (IsDigitAt(text, index))
        {
            index++;
        }

        number = Value(text[start..index]);
        return true;
    }

    // Go's parseInt gives up, as -1, once the value reaches 1e8 before another digit.
    private static int Value(string digits)
    {
        int number = 0;
        foreach (char digit in digits)
        {
            if (number >= 100_000_000)
            {
                return Unbounded;
            }

            number = (number * 10) + digit - '0';
        }

        return number;
    }
}
