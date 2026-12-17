namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>Miller's <c>strftime</c>, <c>strfntime</c>, <c>strptime</c> and <c>strpntime</c>, in UTC.</summary>
internal static class TimeParsingFunctions
{
    /// <summary><c>strftime(sec, format)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The text; empty gives empty, any other non-number an error.</returns>
    public static MillerValue FormatSeconds(MillerFunctionCall call)
    {
        MillerValue seconds = call.Arguments[0];
        return Format(seconds, call.Arguments[1], seconds.IsNumeric ? GmtTimestampFunctions.ToTime(seconds) : null);
    }

    /// <summary><c>strfntime(nsec, format)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The text; empty gives empty, any other non-int an error.</returns>
    public static MillerValue FormatNanoseconds(MillerFunctionCall call)
    {
        MillerValue nanoseconds = call.Arguments[0];
        MillerUtcTime? time = nanoseconds.Kind == MillerValueKind.Int ? MillerUtcTime.FromEpochNanoseconds(nanoseconds.IntValue) : null;
        return Format(nanoseconds, call.Arguments[1], time);
    }

    /// <summary><c>strptime(text, format)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The float seconds, or an error.</returns>
    public static MillerValue ParseSeconds(MillerFunctionCall call) =>
        call.Arguments[1].Kind == MillerValueKind.String ? ParseToSeconds(call.Arguments[0], call.Arguments[1].OutputText) : MillerValue.Error;

    /// <summary><c>strpntime(text, format)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The int nanoseconds, or an error.</returns>
    public static MillerValue ParseNanoseconds(MillerFunctionCall call) =>
        call.Arguments[1].Kind == MillerValueKind.String ? ParseToNanoseconds(call.Arguments[0], call.Arguments[1].OutputText) : MillerValue.Error;

    /// <summary>Parses a string value to float seconds since the epoch.</summary>
    /// <param name="text">The value; anything but a non-empty string is an error.</param>
    /// <param name="format">The format.</param>
    /// <returns>The float seconds, or an error.</returns>
    internal static MillerValue ParseToSeconds(MillerValue text, string format)
    {
        MillerUtcTime? time = Parse(text, format);
        return time is MillerUtcTime parsed ? MillerValue.FromFloat(parsed.EpochSeconds + (parsed.Nanosecond / 1e9)) : MillerValue.Error;
    }

    /// <summary>Parses a string value to int nanoseconds since the epoch.</summary>
    /// <param name="text">The value; anything but a non-empty string is an error.</param>
    /// <param name="format">The format.</param>
    /// <returns>The int nanoseconds, or an error.</returns>
    internal static MillerValue ParseToNanoseconds(MillerValue text, string format)
    {
        MillerUtcTime? time = Parse(text, format);
        return time is MillerUtcTime parsed ? MillerValue.FromInt(unchecked((parsed.EpochSeconds * 1_000_000_000) + parsed.Nanosecond)) : MillerValue.Error;
    }

    private static MillerUtcTime? Parse(MillerValue text, string format) =>
        text.Kind == MillerValueKind.String ? MillerStrptimeParser.Parse(text.OutputText, format) : null;

    private static MillerValue Format(MillerValue instant, MillerValue format, MillerUtcTime? time)
    {
        if (format.Kind != MillerValueKind.String)
        {
            return MillerValue.Error;
        }

        if (instant.Kind == MillerValueKind.Empty)
        {
            return instant;
        }

        string? text = time is MillerUtcTime known ? MillerStrftimeFormatter.Format(known, format.OutputText) : null;
        return text is null ? MillerValue.Error : MillerValue.FromString(text);
    }
}
