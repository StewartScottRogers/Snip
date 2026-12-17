namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>A clock whose every reading is a fixed step after the previous one.</summary>
/// <param name="step">The time between readings.</param>
internal sealed class SteppingTimeProvider(TimeSpan step = default) : TimeProvider
{
    private long ticks;

    /// <inheritdoc/>
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <inheritdoc/>
    public override long GetTimestamp()
    {
        long reading = ticks;
        ticks += step.Ticks;
        return reading;
    }
}
