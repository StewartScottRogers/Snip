namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Miller's <c>strftime_local</c>, <c>strfntime_local</c>, <c>strptime_local</c>, <c>strpntime_local</c>,
/// <c>localtime2sec</c> and <c>localtime2nsec</c>: <c>strftime</c> and <c>strptime</c> in a zone, the zone
/// argument's or else the local one.
/// </summary>
internal static class LocalTimeParsingFunctions
{
    /// <summary>The format <c>localtime2sec</c>, <c>localtime2nsec</c> and <c>localtime2gmt</c> parse with.</summary>
    private static readonly MillerValue LocalTimestampFormat = MillerValue.FromString("%Y-%m-%d %H:%M:%S");

    private static readonly Func<MillerValue, string, MillerTimeZone, MillerValue> ParseToSeconds = TimeParsingFunctions.ParseToSeconds;

    private static readonly Func<MillerValue, string, MillerTimeZone, MillerValue> ParseToNanoseconds = TimeParsingFunctions.ParseToNanoseconds;

    /// <summary><c>strftime_local(sec, format)</c> and <c>strftime_local(sec, format, zone)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The text; an unknown zone is an error, then empty gives empty and any other non-number an error.</returns>
    public static MillerValue FormatSecondsLocal(MillerFunctionCall call) =>
        FormatLocal(call, call.Arguments[1], TimeParsingFunctions.SecondsTime(call.Arguments[0]), 2);

    /// <summary><c>strfntime_local(nsec, format)</c> and <c>strfntime_local(nsec, format, zone)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The text; an unknown zone is an error, then empty gives empty and any other non-int an error.</returns>
    public static MillerValue FormatNanosecondsLocal(MillerFunctionCall call) =>
        FormatLocal(call, call.Arguments[1], TimeParsingFunctions.NanosecondsTime(call.Arguments[0]), 2);

    /// <summary><c>strptime_local(text, format)</c> and <c>strptime_local(text, format, zone)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The float seconds, or an error.</returns>
    public static MillerValue ParseSecondsLocal(MillerFunctionCall call) =>
        ParseLocal(call, call.Arguments[1], 2, ParseToSeconds);

    /// <summary><c>strpntime_local(text, format)</c> and <c>strpntime_local(text, format, zone)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The int nanoseconds, or an error.</returns>
    public static MillerValue ParseNanosecondsLocal(MillerFunctionCall call) =>
        ParseLocal(call, call.Arguments[1], 2, ParseToNanoseconds);

    /// <summary><c>localtime2sec(timestamp)</c> and <c>localtime2sec(timestamp, zone)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The seconds, or an error.</returns>
    public static MillerValue LocalTimeToSeconds(MillerFunctionCall call) =>
        ParseLocal(call, LocalTimestampFormat, 1, ParseToSeconds);

    /// <summary><c>localtime2nsec(timestamp)</c> and <c>localtime2nsec(timestamp, zone)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The int nanoseconds, or an error.</returns>
    public static MillerValue LocalTimeToNanoseconds(MillerFunctionCall call) =>
        ParseLocal(call, LocalTimestampFormat, 1, ParseToNanoseconds);

    /// <summary>
    /// Formats the call's first argument in the zone the argument at <paramref name="zoneIndex"/> names, else the
    /// local zone.
    /// </summary>
    /// <param name="call">The call: the instant, then the format or not, then the zone or not.</param>
    /// <param name="format">The format.</param>
    /// <param name="time">The instant, or <see langword="null"/> when the first argument has the wrong type.</param>
    /// <param name="zoneIndex">The zone argument's place; past the last argument the local zone is used.</param>
    /// <returns>The text, empty, or an error.</returns>
    internal static MillerValue FormatLocal(MillerFunctionCall call, MillerValue format, MillerUtcTime? time, int zoneIndex)
    {
        MillerTimeZone? zone = call.Arguments.Count > zoneIndex
            ? LocalTimeZones.FromArgument(call.Context, call.Arguments[zoneIndex])
            : LocalTimeZones.ForFormatting(call.Context);
        return zone is null ? MillerValue.Error : TimeParsingFunctions.Format(call.Arguments[0], format, time, zone);
    }

    private static MillerValue ParseLocal(MillerFunctionCall call, MillerValue format, int zoneIndex, Func<MillerValue, string, MillerTimeZone, MillerValue> parse)
    {
        if (format.Kind != MillerValueKind.String)
        {
            return MillerValue.Error;
        }

        MillerTimeZone? zone = call.Arguments.Count > zoneIndex
            ? LocalTimeZones.FromParsingArgument(call.Context, call.Arguments[zoneIndex])
            : LocalTimeZones.ForParsing(call.Context);
        return zone is null ? MillerValue.Error : parse(call.Arguments[0], format.OutputText, zone);
    }
}
