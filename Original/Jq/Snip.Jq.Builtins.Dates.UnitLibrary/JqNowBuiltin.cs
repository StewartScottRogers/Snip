using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// jq's <c>now</c>: the clock's seconds since the epoch with microseconds, as <c>gettimeofday</c> gives them.
/// </summary>
/// <param name="clock">The clock.</param>
internal sealed class JqNowBuiltin(TimeProvider clock) : IJqBuiltin
{
    private const long TicksPerMicrosecond = 10;

    /// <inheritdoc/>
    public string Name => "now";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        long ticks = (clock.GetUtcNow() - DateTimeOffset.UnixEpoch).Ticks;
        long seconds = JqCalendar.FloorDivide(ticks, TimeSpan.TicksPerSecond);
        long microseconds = (ticks - (seconds * TimeSpan.TicksPerSecond)) / TicksPerMicrosecond;
        return new JqNumber(seconds + (microseconds / 1_000_000.0));
    }
}
