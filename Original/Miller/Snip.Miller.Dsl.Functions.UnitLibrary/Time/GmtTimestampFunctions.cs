namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Miller's <c>sec2gmt</c>, <c>sec2gmtdate</c>, <c>nsec2gmt</c>, <c>nsec2gmtdate</c>, <c>gmt2sec</c> and
/// <c>gmt2nsec</c>: epoch seconds or nanoseconds to and from ISO 8601 UTC timestamps.
/// </summary>
internal static class GmtTimestampFunctions
{
    /// <summary>The format <c>gmt2sec</c> and <c>gmt2nsec</c> parse with.</summary>
    private const string GmtFormat = "%Y-%m-%dT%H:%M:%SZ";

    /// <summary><c>sec2gmt(sec)</c> and <c>sec2gmt(sec, places)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The timestamp; with one argument a non-number is given back as is.</returns>
    public static MillerValue SecondsToGmt(MillerFunctionCall call)
    {
        MillerValue seconds = call.Arguments[0];
        if (call.Arguments.Count == 1)
        {
            return seconds.IsNumeric ? MillerValue.FromString(FormatGmt(ToTime(seconds), 0)) : seconds;
        }

        MillerValue places = call.Arguments[1];
        return seconds.IsNumeric && places.Kind == MillerValueKind.Int
            ? MillerValue.FromString(FormatGmt(ToTime(seconds), places.IntValue))
            : MillerValue.Error;
    }

    /// <summary><c>sec2gmtdate(sec)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The date; a non-number is given back as is.</returns>
    public static MillerValue SecondsToGmtDate(MillerFunctionCall call)
    {
        MillerValue seconds = call.Arguments[0];
        return seconds.IsNumeric ? FormatDate(ToTime(seconds)) : seconds;
    }

    /// <summary><c>nsec2gmt(nsec)</c> and <c>nsec2gmt(nsec, places)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The timestamp; with two arguments a non-int is given back as is, with one it is an error.</returns>
    public static MillerValue NanosecondsToGmt(MillerFunctionCall call)
    {
        MillerValue nanoseconds = call.Arguments[0];
        bool isInt = nanoseconds.Kind == MillerValueKind.Int;
        if (call.Arguments.Count == 1)
        {
            return isInt ? MillerValue.FromString(FormatGmt(MillerUtcTime.FromEpochNanoseconds(nanoseconds.IntValue), 0)) : MillerValue.Error;
        }

        if (!isInt)
        {
            return nanoseconds;
        }

        MillerValue places = call.Arguments[1];
        return places.Kind == MillerValueKind.Int
            ? MillerValue.FromString(FormatGmt(MillerUtcTime.FromEpochNanoseconds(nanoseconds.IntValue), places.IntValue))
            : MillerValue.Error;
    }

    /// <summary><c>nsec2gmtdate(nsec)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The date; a float is an error and any other non-int is given back as is.</returns>
    public static MillerValue NanosecondsToGmtDate(MillerFunctionCall call)
    {
        MillerValue nanoseconds = call.Arguments[0];
        return nanoseconds.Kind switch
        {
            MillerValueKind.Int => FormatDate(MillerUtcTime.FromEpochNanoseconds(nanoseconds.IntValue)),
            MillerValueKind.Float => MillerValue.Error,
            _ => nanoseconds,
        };
    }

    /// <summary><c>gmt2sec(timestamp)</c>: <c>strptime</c> with <c>%Y-%m-%dT%H:%M:%SZ</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The float seconds, or an error.</returns>
    public static MillerValue GmtToSeconds(MillerFunctionCall call) => TimeParsingFunctions.ParseToSeconds(call.Arguments[0], GmtFormat);

    /// <summary><c>gmt2nsec(timestamp)</c>: <c>strpntime</c> with <c>%Y-%m-%dT%H:%M:%SZ</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The int nanoseconds, or an error.</returns>
    public static MillerValue GmtToNanoseconds(MillerFunctionCall call) => TimeParsingFunctions.ParseToNanoseconds(call.Arguments[0], GmtFormat);

    /// <summary>Gives the instant a numeric seconds value names.</summary>
    /// <param name="seconds">An int or a float.</param>
    /// <returns>The instant.</returns>
    internal static MillerUtcTime ToTime(MillerValue seconds) =>
        seconds.Kind == MillerValueKind.Int ? MillerUtcTime.FromEpochSeconds(seconds.IntValue, 0) : MillerUtcTime.FromFloatSeconds(seconds.FloatValue);

    private static MillerValue FormatDate(MillerUtcTime time) => MillerValue.FromString(MillerStrftimeFormatter.Format(time, "%Y-%m-%d")!);

    private static string FormatGmt(MillerUtcTime time, long places)
    {
        string year = time.Year < 0 ? "-" + MillerStrftimeFormatter.Pad(-time.Year, 3) : MillerStrftimeFormatter.Pad(time.Year, 4);
        string seconds = places <= 0 ? MillerStrftimeFormatter.Pad(time.Second, 2) : MillerStrftimeFormatter.FractionalSeconds(time, (int)Math.Min(places, 9));
        return year + MillerStrftimeFormatter.Format(time, "-%m-%dT%H:%M:") + seconds + "Z";
    }
}
