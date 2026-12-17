namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Miller's <c>sec2localtime</c>, <c>nsec2localtime</c>, <c>sec2localdate</c>, <c>nsec2localdate</c>,
/// <c>gmt2localtime</c> and <c>localtime2gmt</c>: epoch times to and from <c>YYYY-MM-DD HH:MM:SS</c>
/// timestamps in a zone, the zone argument's or else the local one.
/// </summary>
internal static class LocalTimestampFunctions
{
    private static readonly MillerValue DateFormat = MillerValue.FromString("%Y-%m-%d");

    /// <summary><c>sec2localtime(sec)</c>, <c>sec2localtime(sec, places)</c> and <c>sec2localtime(sec, places, zone)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The timestamp; a non-number is given back as is.</returns>
    public static MillerValue SecondsToLocalTime(MillerFunctionCall call)
    {
        MillerValue seconds = call.Arguments[0];
        return seconds.IsNumeric ? FormatLocalTimestamp(call, GmtTimestampFunctions.ToTime(seconds)) : seconds;
    }

    /// <summary><c>nsec2localtime(nsec)</c>, <c>nsec2localtime(nsec, places)</c> and <c>nsec2localtime(nsec, places, zone)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The timestamp; a non-int is given back as is.</returns>
    public static MillerValue NanosecondsToLocalTime(MillerFunctionCall call)
    {
        MillerValue nanoseconds = call.Arguments[0];
        return nanoseconds.Kind == MillerValueKind.Int
            ? FormatLocalTimestamp(call, MillerUtcTime.FromEpochNanoseconds(nanoseconds.IntValue))
            : nanoseconds;
    }

    /// <summary><c>sec2localdate(sec)</c> and <c>sec2localdate(sec, zone)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The date; a non-number is given back as is.</returns>
    public static MillerValue SecondsToLocalDate(MillerFunctionCall call)
    {
        MillerValue seconds = call.Arguments[0];
        return seconds.IsNumeric ? LocalTimeParsingFunctions.FormatLocal(call, DateFormat, TimeParsingFunctions.SecondsTime(seconds), 1) : seconds;
    }

    /// <summary><c>nsec2localdate(nsec)</c> and <c>nsec2localdate(nsec, zone)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The date; a float is an error and any other non-number is given back as is.</returns>
    public static MillerValue NanosecondsToLocalDate(MillerFunctionCall call)
    {
        MillerValue nanoseconds = call.Arguments[0];
        return nanoseconds.IsNumeric ? LocalTimeParsingFunctions.FormatLocal(call, DateFormat, TimeParsingFunctions.NanosecondsTime(nanoseconds), 1) : nanoseconds;
    }

    /// <summary><c>gmt2localtime(timestamp)</c> and <c>gmt2localtime(timestamp, zone)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The local timestamp, or an error for a non-string or a timestamp that does not parse.</returns>
    public static MillerValue GmtToLocalTime(MillerFunctionCall call)
    {
        if (call.Arguments[0].Kind != MillerValueKind.String)
        {
            return MillerValue.Error;
        }

        MillerValue nanoseconds = GmtTimestampFunctions.GmtToNanoseconds(call);
        if (nanoseconds.Kind != MillerValueKind.Int)
        {
            return nanoseconds;
        }

        MillerTimeZone? zone = call.Arguments.Count > 1
            ? LocalTimeZones.FromArgument(call.Context, call.Arguments[1])
            : LocalTimeZones.ForFormatting(call.Context);
        return FormatInZone(MillerUtcTime.FromEpochNanoseconds(nanoseconds.IntValue), 0, zone);
    }

    /// <summary><c>localtime2gmt(timestamp)</c> and <c>localtime2gmt(timestamp, zone)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The ISO 8601 UTC timestamp, or an error.</returns>
    public static MillerValue LocalTimeToGmt(MillerFunctionCall call)
    {
        MillerValue nanoseconds = LocalTimeParsingFunctions.LocalTimeToNanoseconds(call);
        return nanoseconds.Kind == MillerValueKind.Int
            ? MillerValue.FromString(GmtTimestampFunctions.FormatTimestamp(MillerUtcTime.FromEpochNanoseconds(nanoseconds.IntValue), 0, "T") + "Z")
            : MillerValue.Error;
    }

    private static MillerValue FormatLocalTimestamp(MillerFunctionCall call, MillerUtcTime time)
    {
        IReadOnlyList<MillerValue> arguments = call.Arguments;
        if (arguments.Count > 1 && arguments[1].Kind != MillerValueKind.Int)
        {
            return MillerValue.Error;
        }

        long places = arguments.Count > 1 ? arguments[1].IntValue : 0;
        MillerTimeZone? zone = arguments.Count > 2
            ? LocalTimeZones.FromArgument(call.Context, arguments[2])
            : LocalTimeZones.ForFormatting(call.Context);
        return FormatInZone(time, places, zone);
    }

    private static MillerValue FormatInZone(MillerUtcTime time, long places, MillerTimeZone? zone) =>
        zone is null ? MillerValue.Error : MillerValue.FromString(GmtTimestampFunctions.FormatTimestamp(zone.ToWallTime(time).WallTime, places, " "));
}
