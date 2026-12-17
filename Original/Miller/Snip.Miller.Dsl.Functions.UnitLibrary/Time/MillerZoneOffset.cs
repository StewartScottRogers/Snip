using System.Globalization;

namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>The offset from UTC and the abbreviation a time zone has at one instant, as <c>%z</c> and <c>%Z</c> write them.</summary>
/// <param name="OffsetSeconds">The seconds east of UTC.</param>
/// <param name="Abbreviation">The abbreviation <c>%Z</c> writes, such as <c>JST</c> or <c>+03</c>.</param>
internal readonly record struct MillerZoneOffset(long OffsetSeconds, string Abbreviation)
{
    /// <summary>Gets UTC's offset: zero, written <c>UTC</c>.</summary>
    public static MillerZoneOffset Utc { get; } = new(0, "UTC");

    /// <summary>Gets the offset as Go's <c>-0700</c> layout writes it: a sign, then hours and minutes, seconds dropped.</summary>
    public string NumericOffset
    {
        get
        {
            long minutes = Math.Abs(this.OffsetSeconds) / 60;
            return (this.OffsetSeconds < 0 ? "-" : "+") + (minutes / 60).ToString("00", CultureInfo.InvariantCulture) + (minutes % 60).ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
