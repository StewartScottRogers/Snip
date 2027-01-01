using System.Globalization;

namespace Snip.Fzf.Filter;

/// <summary>
/// fzf 0.76.0's <c>--bench</c> (<c>src/core.go</c>, MIT): repeats a search for a duration and gives its line of timings. It keeps only
/// the count, total, least and most of the times, so a long duration takes no more memory than a short one; fzf keeps every time.
/// </summary>
internal static class FzfBench
{
    /// <summary>Runs <paramref name="search"/> at least once, and again until <paramref name="duration"/> has passed.</summary>
    /// <param name="search">Searches once and gives how many items matched.</param>
    /// <param name="items">How many items are searched.</param>
    /// <param name="duration">How long to go on.</param>
    /// <param name="ingestion">How long reading the input took.</param>
    /// <param name="clock">Times the searches.</param>
    /// <param name="cancellationToken">Stops it between two searches.</param>
    /// <returns>The line, with its newline.</returns>
    public static string Run(Func<int> search, int items, TimeSpan duration, TimeSpan ingestion, TimeProvider clock, CancellationToken cancellationToken)
    {
        long started = clock.GetTimestamp();
        long iterations = 0;
        TimeSpan total = TimeSpan.Zero;
        TimeSpan least = TimeSpan.MaxValue;
        TimeSpan most = TimeSpan.Zero;
        int matches;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            long before = clock.GetTimestamp();
            matches = search();
            TimeSpan time = clock.GetElapsedTime(before);
            iterations++;
            total += time;
            least = time < least ? time : least;
            most = time > most ? time : most;
        }
        while (clock.GetElapsedTime(started) < duration);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"  {iterations} iterations  avg: {Milliseconds(total / iterations):F2}ms  min: {Milliseconds(least):F2}ms  max: {Milliseconds(most):F2}ms  total: {total.TotalSeconds:F2}s  items: {items}  matches: {matches} ({(double)matches / items * 100:F2}%)  ingestion: {Milliseconds(ingestion):F2}ms\n");
    }

    // fzf takes whole microseconds and shows them as milliseconds.
    private static double Milliseconds(TimeSpan time) => (double)(time.Ticks / TimeSpan.TicksPerMicrosecond) / 1000;
}
