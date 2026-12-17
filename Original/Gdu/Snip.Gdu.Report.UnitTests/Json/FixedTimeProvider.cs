namespace Snip.Gdu.Report.Json;

/// <summary>A clock stopped at one instant, for the export header's timestamp.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
