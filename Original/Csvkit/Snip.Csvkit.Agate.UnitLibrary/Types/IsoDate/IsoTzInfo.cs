namespace Snip.Csvkit.Agate.Types.IsoDate;

/// <summary>isodate 0.7.2's <c>isotzinfo.py</c>: the time zone designator pattern and <c>build_tzinfo</c>.</summary>
internal static class IsoTzInfo
{
    /// <summary>
    /// Ports <c>TZ_REGEX</c> (<c>isotzinfo.py</c> lines 12-14) with .NET's group syntax: empty, <c>Z</c>,
    /// or a sign, two hour digits and optionally two minute digits after an optional colon.
    /// </summary>
    public const string TzRegex = "(?<tzname>(Z|(?<tzsign>[+-])(?<tzhour>[0-9]{2})(:?(?<tzmin>[0-9]{2}))?)?)";

    /// <summary>
    /// Ports <c>build_tzinfo</c> (<c>isotzinfo.py</c> lines 19-33): no tzinfo for an empty name, UTC for
    /// <c>Z</c>, otherwise <c>FixedOffset(sign * tzhour, sign * tzmin)</c>.
    /// </summary>
    /// <param name="tzname">The designator matched, empty when there is none.</param>
    /// <param name="tzsign">The sign matched.</param>
    /// <param name="tzhour">The hours.</param>
    /// <param name="tzmin">The minutes.</param>
    /// <returns>The offset, or <see langword="null"/> when there is no designator.</returns>
    public static TimeSpan? BuildTzInfo(string tzname, string tzsign, int tzhour, int tzmin)
    {
        if (tzname.Length == 0)
        {
            return null;
        }

        if (tzname == "Z")
        {
            return TimeSpan.Zero;
        }

        int sign = tzsign == "-" ? -1 : 1;
        return TimeSpan.FromHours(sign * tzhour) + TimeSpan.FromMinutes(sign * tzmin);
    }
}
