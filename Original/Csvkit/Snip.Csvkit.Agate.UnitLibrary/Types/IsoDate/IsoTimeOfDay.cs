namespace Snip.Csvkit.Agate.Types.IsoDate;

/// <summary>
/// The <c>datetime.time</c> isodate 0.7.2's <c>parse_time</c> returns: hour, minute, second and
/// microsecond already checked as <c>time()</c> checks them, and the offset of its tzinfo.
/// </summary>
/// <param name="Hour">The hour, 0 to 23.</param>
/// <param name="Minute">The minute, 0 to 59.</param>
/// <param name="Second">The second, 0 to 59.</param>
/// <param name="Microsecond">The microsecond, 0 to 999999.</param>
/// <param name="UtcOffset">
/// The tzinfo's offset: <see langword="null"/> for none, zero for isodate's <c>UTC</c>, otherwise its
/// <c>FixedOffset</c>, which isodate does not limit to a day.
/// </param>
public sealed record IsoTimeOfDay(int Hour, int Minute, int Second, int Microsecond, TimeSpan? UtcOffset);
