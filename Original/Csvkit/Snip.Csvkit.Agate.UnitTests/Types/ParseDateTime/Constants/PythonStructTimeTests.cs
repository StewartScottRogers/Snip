using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

/// <summary>Pins <c>time.localtime()</c> as <see cref="PythonStructTime.LocalTime"/> reads it.</summary>
[TestClass]
public sealed class PythonStructTimeTests
{
    /// <summary><c>tm_wday</c> is 0 for Monday, <c>tm_yday</c> counts from 1, <c>tm_isdst</c> follows the zone's daylight saving time.</summary>
    [TestMethod]
    public void LocalTime_ReadsLocalClockAndDaylightSaving()
    {
        FixedTimeProvider summer = new(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero));
        FixedTimeProvider winter = new(new DateTimeOffset(2024, 12, 29, 10, 0, 0, TimeSpan.Zero));

        Assert.AreEqual(new PythonStructTime(2024, 7, 1, 12, 0, 0, 0, 183, 1), PythonStructTime.LocalTime(summer));
        Assert.AreEqual(new PythonStructTime(2024, 12, 29, 11, 0, 0, 6, 364, 0), PythonStructTime.LocalTime(winter));
    }

    /// <summary>A clock fixed at one instant, in a zone an hour east of UTC with daylight saving from 1 March to 1 October.</summary>
    internal sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone(
            "Test/Summer",
            TimeSpan.FromHours(1),
            "Test/Summer",
            "Test/Standard",
            "Test/Daylight",
            [
                TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
                    DateTime.MinValue.Date,
                    DateTime.MaxValue.Date,
                    TimeSpan.FromHours(1),
                    TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 1),
                    TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 3, 0, 0), 10, 1)),
            ]);

        /// <inheritdoc/>
        public override TimeZoneInfo LocalTimeZone => Zone;

        /// <inheritdoc/>
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
