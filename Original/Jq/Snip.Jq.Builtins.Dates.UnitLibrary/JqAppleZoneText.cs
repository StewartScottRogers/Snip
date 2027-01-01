namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// A <c>TZ</c> string as Apple's Libc reads one, written independently after its published <c>localtime.c</c>
/// (Libc-1752.120.2, public domain) and not yet measured on a Mac. It takes the whole string or none of it, and needs
/// an offset.
/// </summary>
internal static class JqAppleZoneText
{
    private const long SecondsPerHour = 3600;

    private const int LargestOffsetHours = (24 * 7) - 1;

    /// <summary>Reads a <c>TZ</c> string.</summary>
    /// <param name="text">The string.</param>
    /// <returns>The zone, or <see langword="null"/> when Apple's Libc refuses the string.</returns>
    public static JqPosixZone? Parse(string text)
    {
        JqZoneTextScanner scanner = new(text);
        if (ReadName(scanner) is not { } name || ReadOffset(scanner) is not { } offset)
        {
            return null;
        }

        return scanner.IsAtEnd ? JqPosixZone.Fixed(name, offset) : WithDaylight(scanner, (name, offset));
    }

    private static JqPosixZone? WithDaylight(JqZoneTextScanner scanner, (string Name, long OffsetSeconds) standard)
    {
        if (ReadName(scanner) is not { } name || DaylightOffset(scanner, standard.OffsetSeconds) is not { } offset
            || ReadRules(scanner) is not { } rules)
        {
            return null;
        }

        return new JqPosixZone(standard, (name, offset), rules.Start, rules.End, isStandardBeforeFirstChangeOf1970: true);
    }
    private static string? ReadName(JqZoneTextScanner scanner)
    {
        if (!scanner.TryRead('<'))
        {
            return scanner.ReadWhile(character => !char.IsAsciiDigit(character) && character is not (',' or '-' or '+'));
        }

        string name = scanner.ReadWhile(character => character != '>');
        return scanner.TryRead('>') ? name : null;
    }

    private static long? DaylightOffset(JqZoneTextScanner scanner, long standardOffset) =>
        scanner.Next is '\0' or ',' or ';' ? standardOffset + SecondsPerHour : ReadOffset(scanner);

    /// <summary>An offset or a time: a sign, hours to 167, minutes and seconds. The sign is the string's own.</summary>
    private static long? ReadSignedSeconds(JqZoneTextScanner scanner)
    {
        bool negative = scanner.ReadMinusSign();
        if (scanner.ReadNumber() is not { } hours || hours > LargestOffsetHours)
        {
            return null;
        }

        long? total = AddParts(scanner, hours * SecondsPerHour);
        return negative ? -total : total;
    }

    /// <summary>Adds the minutes and seconds after colons, or gives none when one is out of range.</summary>
    private static long? AddParts(JqZoneTextScanner scanner, long hourSeconds)
    {
        int minutes = scanner.ReadAfterColon() ?? int.MaxValue;
        int seconds = scanner.ReadAfterColon() ?? int.MaxValue;
        return minutes <= 59 && seconds <= 60 ? hourSeconds + (minutes * 60) + seconds : null;
    }

    /// <summary>An offset counts west of Greenwich in the string, and east of it here.</summary>
    private static long? ReadOffset(JqZoneTextScanner scanner) => -ReadSignedSeconds(scanner);

    private static (JqZoneRule Start, JqZoneRule End)? ReadRules(JqZoneTextScanner scanner)
    {
        if (scanner.IsAtEnd)
        {
            return (JqZoneRule.UnitedStatesStart, JqZoneRule.UnitedStatesEnd);
        }

        return scanner.TryRead(',') || scanner.TryRead(';') ? ReadRulePair(scanner) : null;
    }

    private static (JqZoneRule Start, JqZoneRule End)? ReadRulePair(JqZoneTextScanner scanner)
    {
        if (ReadRule(scanner) is not { } start || !scanner.TryRead(',') || ReadRule(scanner) is not { } end)
        {
            return null;
        }

        return scanner.IsAtEnd ? (start, end) : null;
    }

    private static JqZoneRule? ReadRule(JqZoneTextScanner scanner)
    {
        if (JqZoneRuleText.ReadDay(scanner, 1, 365) is not { } rule)
        {
            return null;
        }

        if (!scanner.TryRead('/'))
        {
            return rule with { TimeSeconds = JqZoneRule.UsualTimeSeconds };
        }

        return ReadSignedSeconds(scanner) is { } time ? rule with { TimeSeconds = time } : null;
    }
}
