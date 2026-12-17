namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>Miller's <c>strftime</c>, <c>strfntime</c>, <c>strptime</c> and <c>strpntime</c>, in UTC.</summary>
internal static class TimeParsingFunctions
{
    /// <summary><c>strftime(sec, format)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The text; empty gives empty, any other non-number an error.</returns>
    public static MillerValue FormatSeconds(MillerFunctionCall call) =>
        Format(call.Arguments[0], call.Arguments[1], SecondsTime(call.Arguments[0]), MillerTimeZone.Utc);

    /// <summary><c>strfntime(nsec, format)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The text; empty gives empty, any other non-int an error.</returns>
    public static MillerValue FormatNanoseconds(MillerFunctionCall call) =>
        Format(call.Arguments[0], call.Arguments[1], NanosecondsTime(call.Arguments[0]), MillerTimeZone.Utc);

    /// <summary><c>strptime(text, format)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The float seconds, or an error.</returns>
    public static MillerValue ParseSeconds(MillerFunctionCall call) =>
        call.Arguments[1].Kind == MillerValueKind.String ? ParseToSeconds(call.Arguments[0], call.Arguments[1].OutputText, MillerTimeZone.Utc) : MillerValue.Error;

    /// <summary><c>strpntime(text, format)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The int nanoseconds, or an error.</returns>
    public static MillerValue ParseNanoseconds(MillerFunctionCall call) =>
        call.Arguments[1].Kind == MillerValueKind.String ? ParseToNanoseconds(call.Arguments[0], call.Arguments[1].OutputText, MillerTimeZone.Utc) : MillerValue.Error;

    /// <summary>Gives the instant a seconds value names.</summary>
    /// <param name="seconds">The value.</param>
    /// <returns>The instant, or <see langword="null"/> when the value is not a number.</returns>
    internal static MillerUtcTime? SecondsTime(MillerValue seconds) =>
        seconds.IsNumeric ? GmtTimestampFunctions.ToTime(seconds) : null;

    /// <summary>Gives the instant a nanoseconds value names.</summary>
    /// <param name="nanoseconds">The value.</param>
    /// <returns>The instant, or <see langword="null"/> when the value is not an int.</returns>
    internal static MillerUtcTime? NanosecondsTime(MillerValue nanoseconds) =>
        nanoseconds.Kind == MillerValueKind.Int ? MillerUtcTime.FromEpochNanoseconds(nanoseconds.IntValue) : null;

    /// <summary>Parses a string value, a wall-clock time in <paramref name="zone"/>, to float seconds since the epoch.</summary>
    /// <param name="text">The value; anything but a non-empty string is an error.</param>
    /// <param name="format">The format.</param>
    /// <param name="zone">The zone the text's wall-clock time is in.</param>
    /// <returns>The float seconds, or an error.</returns>
    internal static MillerValue ParseToSeconds(MillerValue text, string format, MillerTimeZone zone)
    {
        MillerUtcTime? time = Parse(text, format, zone);
        return time is MillerUtcTime parsed ? MillerValue.FromFloat(parsed.EpochSeconds + (parsed.Nanosecond / 1e9)) : MillerValue.Error;
    }

    /// <summary>Parses a string value, a wall-clock time in <paramref name="zone"/>, to int nanoseconds since the epoch.</summary>
    /// <param name="text">The value; anything but a non-empty string is an error.</param>
    /// <param name="format">The format.</param>
    /// <param name="zone">The zone the text's wall-clock time is in.</param>
    /// <returns>The int nanoseconds, or an error.</returns>
    internal static MillerValue ParseToNanoseconds(MillerValue text, string format, MillerTimeZone zone)
    {
        MillerUtcTime? time = Parse(text, format, zone);
        return time is MillerUtcTime parsed ? MillerValue.FromInt(unchecked((parsed.EpochSeconds * 1_000_000_000) + parsed.Nanosecond)) : MillerValue.Error;
    }

    /// <summary>
    /// Formats an instant in <paramref name="zone"/> as Miller's strftime helper does: an empty instant is
    /// given back first, then a non-string format, an instant of the wrong type or a rejected format letter
    /// is an error.
    /// </summary>
    /// <param name="instant">The instant argument.</param>
    /// <param name="format">The format argument.</param>
    /// <param name="time">The instant, or <see langword="null"/> when the argument has the wrong type.</param>
    /// <param name="zone">The zone to show the time in.</param>
    /// <returns>The text, empty, or an error.</returns>
    internal static MillerValue Format(MillerValue instant, MillerValue format, MillerUtcTime? time, MillerTimeZone zone)
    {
        if (instant.Kind == MillerValueKind.Empty)
        {
            return instant;
        }

        if (format.Kind != MillerValueKind.String || time is not MillerUtcTime known)
        {
            return MillerValue.Error;
        }

        (MillerUtcTime wallTime, MillerZoneOffset offset) = zone.ToWallTime(known);
        string? text = MillerStrftimeFormatter.Format(wallTime, format.OutputText, offset);
        return text is null ? MillerValue.Error : MillerValue.FromString(text);
    }

    private static MillerUtcTime? Parse(MillerValue text, string format, MillerTimeZone zone) =>
        text.Kind == MillerValueKind.String ? MillerStrptimeParser.Parse(text.OutputText, format, zone) : null;
}
