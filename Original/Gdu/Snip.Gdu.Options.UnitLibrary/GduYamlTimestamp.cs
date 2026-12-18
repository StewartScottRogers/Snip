namespace Snip.Gdu.Options;

/// <summary>
/// yaml.v3's resolution of a plain scalar to <c>!!timestamp</c>: Go's <c>time.Parse</c> with the
/// layouts <c>2006-1-2T15:4:5.999999999Z07:00</c> (or a lower-case <c>t</c>),
/// <c>2006-1-2 15:4:5.999999999</c> and <c>2006-1-2</c>, so <c>2024-1-2</c> and
/// <c>2024-01-01T10:00:00Z</c> are timestamps but <c>2024-02-30</c> is a string.
/// </summary>
internal static class GduYamlTimestamp
{
    private const string TimeSeparators = "Tt ";
    private const string OffsetSigns = "+-";

    /// <summary>Whether <paramref name="text"/> resolves to a timestamp.</summary>
    public static bool IsTimestamp(string text)
    {
        int position = 0;
        if (!ReadDate(text, ref position))
        {
            return false;
        }

        return position == text.Length || IsTimeAndZone(text, position);
    }

    /// <summary>Reads <c>2006-1-2</c>: four digits of year, a month and a day of one or two digits.</summary>
    private static bool ReadDate(string text, ref int position)
    {
        if (!ReadDigits(text, ref position, 4, 4, out int year) || !ReadSeparated(text, ref position, '-', out int month))
        {
            return false;
        }

        return ReadSeparated(text, ref position, '-', out int day) && IsRealDate(year, month, day);
    }

    private static bool IsRealDate(int year, int month, int day)
    {
        if (month < 1 || month > 12 || day < 1)
        {
            return false;
        }

        // Go's proleptic calendar has a year 0, a leap year like 2000.
        return day <= DateTime.DaysInMonth(year == 0 ? 2000 : year, month);
    }

    /// <summary>After the date: a separator, the time, then a zone after <c>T</c> or <c>t</c> and nothing after a space.</summary>
    private static bool IsTimeAndZone(string text, int position)
    {
        char separator = text[position++];
        if (!TimeSeparators.Contains(separator, StringComparison.Ordinal) || !ReadTime(text, ref position))
        {
            return false;
        }

        return separator == ' ' ? position == text.Length : IsZone(text[position..]);
    }

    /// <summary>Reads <c>15:4:5</c> and an optional fraction of a second (<c>.5</c> or <c>,5</c>, any number of digits).</summary>
    private static bool ReadTime(string text, ref int position)
    {
        if (!ReadDigits(text, ref position, 1, 2, out int hour) || !ReadSeparated(text, ref position, ':', out int minute))
        {
            return false;
        }

        if (!ReadSeparated(text, ref position, ':', out int second))
        {
            return false;
        }

        SkipFraction(text, ref position);
        return hour < 24 && minute < 60 && second < 60;
    }

    private static void SkipFraction(string text, ref int position)
    {
        int fractionEnd = position + 1;
        if (position < text.Length && text[position] is '.' or ',' && ReadDigits(text, ref fractionEnd, 1, int.MaxValue, out _))
        {
            position = fractionEnd;
        }
    }

    /// <summary>Whether <paramref name="zone"/>, all that is left, is <c>Z</c> or <c>±hh:mm</c>.</summary>
    private static bool IsZone(string zone)
    {
        if (zone == "Z")
        {
            return true;
        }

        return zone.Length == 6 && OffsetSigns.Contains(zone[0], StringComparison.Ordinal) && IsOffset(zone);
    }

    private static bool IsOffset(string zone)
    {
        int position = 1;
        if (!ReadDigits(zone, ref position, 2, 2, out int hours) || !ReadSeparated(zone, ref position, ':', out int minutes))
        {
            return false;
        }

        return position == zone.Length && hours <= 24 && minutes <= 60;
    }

    private static bool ReadSeparated(string text, ref int position, char separator, out int value)
    {
        value = 0;
        if (position >= text.Length || text[position] != separator)
        {
            return false;
        }

        position++;
        return ReadDigits(text, ref position, 1, 2, out value);
    }

    /// <summary>Reads between <paramref name="fewest"/> and <paramref name="most"/> ASCII digits.</summary>
    private static bool ReadDigits(string text, ref int position, int fewest, int most, out int value)
    {
        value = 0;
        int start = position;
        while (position < text.Length && position - start < most && char.IsAsciiDigit(text[position]))
        {
            value = (value * 10) + (text[position] - '0');
            position++;
        }

        return position - start >= fewest;
    }
}
