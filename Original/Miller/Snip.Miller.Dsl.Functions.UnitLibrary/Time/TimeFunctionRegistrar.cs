namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>Adds the implementations of Miller's Time function class to a registry.</summary>
internal static class TimeFunctionRegistrar
{
    /// <summary>
    /// Adds this class's implementations to <paramref name="registry"/>: the UTC, duration and clock
    /// functions, and the local-time functions that take a zone argument or the <c>TZ</c> value.
    /// </summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.Register("datediff", new MillerFunction(DateDiffFunction.DateDiff));
        registry.Register("dhms2fsec", new MillerFunction(DurationFunctions.DhmsToFloatSeconds));
        registry.Register("dhms2sec", new MillerFunction(DurationFunctions.DhmsToSeconds));
        registry.Register("fsec2dhms", new MillerFunction(DurationFunctions.FloatSecondsToDhms));
        registry.Register("fsec2hms", new MillerFunction(DurationFunctions.FloatSecondsToHms));
        registry.Register("gmt2localtime", new MillerFunction(LocalTimestampFunctions.GmtToLocalTime));
        registry.Register("gmt2nsec", new MillerFunction(GmtTimestampFunctions.GmtToNanoseconds));
        registry.Register("gmt2sec", new MillerFunction(GmtTimestampFunctions.GmtToSeconds));
        registry.Register("hms2fsec", new MillerFunction(DurationFunctions.HmsToFloatSeconds));
        registry.Register("hms2sec", new MillerFunction(DurationFunctions.HmsToSeconds));
        registry.Register("localtime2gmt", new MillerFunction(LocalTimestampFunctions.LocalTimeToGmt));
        registry.Register("localtime2nsec", new MillerFunction(LocalTimeParsingFunctions.LocalTimeToNanoseconds));
        registry.Register("localtime2sec", new MillerFunction(LocalTimeParsingFunctions.LocalTimeToSeconds));
        registry.Register("nsec2gmt", new MillerFunction(GmtTimestampFunctions.NanosecondsToGmt));
        registry.Register("nsec2gmtdate", new MillerFunction(GmtTimestampFunctions.NanosecondsToGmtDate));
        registry.Register("nsec2localdate", new MillerFunction(LocalTimestampFunctions.NanosecondsToLocalDate));
        registry.Register("nsec2localtime", new MillerFunction(LocalTimestampFunctions.NanosecondsToLocalTime));
        registry.Register("sec2dhms", new MillerFunction(DurationFunctions.SecondsToDhms));
        registry.Register("sec2gmt", new MillerFunction(GmtTimestampFunctions.SecondsToGmt));
        registry.Register("sec2gmtdate", new MillerFunction(GmtTimestampFunctions.SecondsToGmtDate));
        registry.Register("sec2hms", new MillerFunction(DurationFunctions.SecondsToHms));
        registry.Register("sec2localdate", new MillerFunction(LocalTimestampFunctions.SecondsToLocalDate));
        registry.Register("sec2localtime", new MillerFunction(LocalTimestampFunctions.SecondsToLocalTime));
        registry.Register("strfntime", new MillerFunction(TimeParsingFunctions.FormatNanoseconds));
        registry.Register("strfntime_local", new MillerFunction(LocalTimeParsingFunctions.FormatNanosecondsLocal));
        registry.Register("strftime", new MillerFunction(TimeParsingFunctions.FormatSeconds));
        registry.Register("strftime_local", new MillerFunction(LocalTimeParsingFunctions.FormatSecondsLocal));
        registry.Register("strpntime", new MillerFunction(TimeParsingFunctions.ParseNanoseconds));
        registry.Register("strpntime_local", new MillerFunction(LocalTimeParsingFunctions.ParseNanosecondsLocal));
        registry.Register("strptime", new MillerFunction(TimeParsingFunctions.ParseSeconds));
        registry.Register("strptime_local", new MillerFunction(LocalTimeParsingFunctions.ParseSecondsLocal));
        registry.Register("sysntime", new MillerFunction(ClockFunctions.SystemNanoTime));
        registry.Register("systime", new MillerFunction(ClockFunctions.SystemTime));
        registry.Register("systimeint", new MillerFunction(ClockFunctions.SystemTimeInt));
        registry.Register("upntime", new MillerFunction(ClockFunctions.UpNanoTime));
        registry.Register("uptime", new MillerFunction(ClockFunctions.UpTime));
    }
}
