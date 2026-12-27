namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// A <c>TZ</c> string as glibc reads one, written from measuring jq-1.8.2's Linux build. glibc refuses none: what it
/// cannot read it leaves out, so <c>Bogus/Zone</c> is a zone named <c>Bogus</c> with no offset.
/// </summary>
internal static class JqGlibcZoneText
{
    private const int ShortestName = 3;

    private const long SecondsPerHour = 3600;

    /// <summary>Reads a <c>TZ</c> string.</summary>
    /// <param name="text">The string.</param>
    /// <returns>The zone, which is UTC without a name when even the first name cannot be read.</returns>
    public static JqPosixZone Parse(string text)
    {
        JqZoneTextScanner scanner = new(text);
        if (ReadName(scanner) is not { } name)
        {
            return JqPosixZone.Fixed(string.Empty, 0);
        }

        if (ReadOffset(scanner) is not { } offset)
        {
            return Unfinished((name, 0));
        }

        return scanner.IsAtEnd ? JqPosixZone.Fixed(name, offset) : WithDaylight(scanner, (name, offset));
    }

    private static JqPosixZone WithDaylight(JqZoneTextScanner scanner, (string Name, long OffsetSeconds) standard)
    {
        if (ReadName(scanner) is not { } name)
        {
            return Unfinished(standard);
        }

        (string, long) daylight = (name, ReadOffset(scanner) ?? standard.OffsetSeconds + SecondsPerHour);
        (JqZoneRule start, JqZoneRule end) = ReadRules(scanner);
        return new JqPosixZone(standard, daylight, start, end);
    }
    /// <summary>What glibc keeps when it stops early: daylight saving time without a name, offset or rules.</summary>
    private static JqPosixZone Unfinished((string, long) standard) => new(standard, (string.Empty, 0), default, default);

    /// <summary>Three or more letters, or three or more letters, digits and signs between angle brackets.</summary>
    private static string? ReadName(JqZoneTextScanner scanner) =>
        scanner.TryRead('<') ? ReadQuotedName(scanner) : LongEnough(scanner.ReadWhile(char.IsAsciiLetter));

    private static string? ReadQuotedName(JqZoneTextScanner scanner)
    {
        string name = scanner.ReadWhile(IsQuotedNameCharacter);
        return scanner.TryRead('>') ? LongEnough(name) : null;
    }

    private static string? LongEnough(string name) => name.Length >= ShortestName ? name : null;

    private static bool IsQuotedNameCharacter(char character) => char.IsAsciiLetterOrDigit(character) || character is '+' or '-';

    /// <summary>An offset west of Greenwich, hours to 24, given back positive east of it.</summary>
    private static long? ReadOffset(JqZoneTextScanner scanner)
    {
        bool east = scanner.ReadMinusSign();
        if (scanner.ReadNumber() is not { } hours)
        {
            return null;
        }

        int minutes = Math.Min(scanner.ReadAfterColon() ?? 0, 59);
        int seconds = Math.Min(scanner.ReadAfterColon() ?? 0, 59);
        long west = (Math.Min(hours, 24) * SecondsPerHour) + (minutes * 60) + seconds;
        return east ? west : -west;
    }

    /// <summary>
    /// The two rules after the names. Without any, or with only one, those of the United States stand in; text that is no
    /// rule leaves the 1st of January for both.
    /// </summary>
    private static (JqZoneRule Start, JqZoneRule End) ReadRules(JqZoneTextScanner scanner)
    {
        if (scanner.IsAtEnd || scanner.IsLoneComma)
        {
            return (JqZoneRule.UnitedStatesStart, JqZoneRule.UnitedStatesEnd);
        }

        return scanner.TryRead(',') && ReadRule(scanner) is { } start ? WithEnd(scanner, start) : default;
    }

    private static (JqZoneRule Start, JqZoneRule End) WithEnd(JqZoneTextScanner scanner, JqZoneRule start)
    {
        if (!scanner.TryRead(','))
        {
            return (start, JqZoneRule.UnitedStatesEnd);
        }

        return ReadRule(scanner) is { } end ? (start, end) : default;
    }

    private static JqZoneRule? ReadRule(JqZoneTextScanner scanner)
    {
        if (JqZoneRuleText.ReadDay(scanner, 0, int.MaxValue) is not { } rule)
        {
            return null;
        }

        return rule with { TimeSeconds = scanner.TryRead('/') ? ReadTime(scanner) : JqZoneRule.UsualTimeSeconds };
    }

    /// <summary>The time after a slash, which may be negative or past a day; 02:00 when there is no number.</summary>
    private static long ReadTime(JqZoneTextScanner scanner)
    {
        bool negative = scanner.ReadMinusSign();
        if (scanner.ReadNumber() is not { } hours)
        {
            return JqZoneRule.UsualTimeSeconds;
        }

        int minutes = scanner.ReadAfterColon() ?? 0;
        int seconds = scanner.ReadAfterColon() ?? 0;
        long time = (hours * SecondsPerHour) + (minutes * 60L) + seconds;
        return negative ? -time : time;
    }
}
