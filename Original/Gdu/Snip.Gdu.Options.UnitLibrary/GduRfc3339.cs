namespace Snip.Gdu.Options;

/// <summary>
/// The shape gdu's time filter accepts as an RFC3339 timestamp:
/// <c>YYYY-MM-DDTHH:MM:SS</c>, an optional fraction of a second, then <c>Z</c> or <c>+HH:MM</c>
/// or <c>-HH:MM</c>. Whether the fields name a real instant is left to the caller.
/// </summary>
internal static class GduRfc3339
{
    // In a shape, '9' stands for any ASCII digit and '±' for '+' or '-'; every other character is itself.
    private const string DateAndTime = "9999-99-99T99:99:99";
    private const string Offset = "±99:99";

    /// <summary>Whether <paramref name="text"/> has the shape of an RFC3339 timestamp.</summary>
    public static bool IsTimestamp(string text)
    {
        if (!Matches(text, 0, DateAndTime))
        {
            return false;
        }

        int zone = FractionEnd(text, DateAndTime.Length);
        return text[zone..] == "Z" || (text.Length - zone == Offset.Length && Matches(text, zone, Offset));
    }

    private static int FractionEnd(string text, int start)
    {
        int digits = 0;
        if (start < text.Length && text[start] == '.')
        {
            digits = text.Skip(start + 1).TakeWhile(char.IsAsciiDigit).Count();
        }

        return digits > 0 ? start + 1 + digits : start;
    }

    private static bool Matches(string text, int start, string shape)
    {
        if (text.Length - start < shape.Length)
        {
            return false;
        }

        for (int index = 0; index < shape.Length; index++)
        {
            if (!MatchesCharacter(text[start + index], shape[index]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool MatchesCharacter(char character, char shape) => shape switch
    {
        '9' => char.IsAsciiDigit(character),
        '±' => character is '+' or '-',
        _ => character == shape,
    };
}
