namespace Snip.Gdu;

/// <summary>A clock that always reads one instant, so no time passes between two timestamps either.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;

    public override long GetTimestamp() => 0;
}
