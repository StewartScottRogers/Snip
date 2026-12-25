using System.Globalization;
using Snip.Miller.Verbs.Stats.Stats1;

namespace Snip.Miller.Verbs.BootstrapCi;

/// <summary>Computes a statistic of some values and its bootstrap confidence interval: two percentiles of the same statistic over resamples drawn with replacement.</summary>
/// <param name="settings">The number of resamples, the confidence level, and whether percentiles interpolate.</param>
/// <param name="draws">The run's random numbers.</param>
internal sealed class ConfidenceIntervalEstimator(BootstrapCiSettings settings, IVerbRandomDraws draws)
{
    /// <summary>Estimates one statistic. It draws once for each value of each resample.</summary>
    /// <param name="statisticName">A name <c>stats1 -a</c> knows.</param>
    /// <param name="values">The values, at least one.</param>
    /// <param name="cancellation">Stops the drawing, which looks at it at every draw, and the sorting.</param>
    /// <returns>The statistic over the values themselves, and the interval's low and high ends.</returns>
    public (MillerValue Estimate, MillerValue Low, MillerValue High) Estimate(string statisticName, IReadOnlyList<MillerValue> values, CancellationToken cancellation)
    {
        // The resampled statistics are held in arrays, so more than fit in one can only end this way, and saying so
        // first saves the hours and the memory it takes to get there (ADR-0288).
        if (settings.ResampleCount > Array.MaxLength)
        {
            throw OutOfMemory();
        }

        try
        {
            MillerValue estimate = this.Compute(statisticName, values, cancellation);
            (MillerValue low, MillerValue high) = this.IntervalOf(statisticName, values, cancellation);
            return (estimate, low, high);
        }
        catch (OutOfMemoryException)
        {
            throw OutOfMemory();
        }
    }

    private static VerbStoppedException OutOfMemory() => new("fatal error: runtime: out of memory\n") { ExitCode = 2 };

    private (MillerValue Low, MillerValue High) IntervalOf(string statisticName, IReadOnlyList<MillerValue> values, CancellationToken cancellation)
    {
        double alpha = (1.0 - settings.ConfidenceLevel) / 2.0;
        Stats1Statistic low = this.MakePercentile(100.0 * alpha, cancellation);
        Stats1Statistic high = this.MakePercentile(100.0 * (1.0 - alpha), cancellation);

        // Each resample writes the text of a mode anew; a deeply nested value's is long, so equal texts are held once.
        Dictionary<string, MillerValue> heldTexts = new(StringComparer.Ordinal);
        for (long resample = 0; resample < settings.ResampleCount; resample++)
        {
            MillerValue statistic = this.Compute(statisticName, this.Resample(values, cancellation), cancellation);
            if (statistic.Kind == MillerValueKind.String && !heldTexts.TryAdd(statistic.OutputText, statistic))
            {
                statistic = heldTexts[statistic.OutputText];
            }

            low.Ingest(statistic);
            high.Ingest(statistic);
        }

        if (settings.Interpolate && double.IsNaN(settings.ConfidenceLevel))
        {
            // Go turns the percentile that is not a number into the least int, and reads the place after it.
            throw new VerbStoppedException("panic: runtime error: index out of range [-9223372036854775807]\n") { ExitCode = 2 };
        }

        return (low.Emit(), high.Emit());
    }

    /// <summary>Draws as many of the values as there are, with replacement, one draw each.</summary>
    private IEnumerable<MillerValue> Resample(IReadOnlyList<MillerValue> values, CancellationToken cancellation)
    {
        for (int drawn = 0; drawn < values.Count; drawn++)
        {
            cancellation.ThrowIfCancellationRequested();
            yield return values[(int)(draws.NextInt63() % values.Count)];
        }
    }

    private MillerValue Compute(string statisticName, IEnumerable<MillerValue> values, CancellationToken cancellation)
    {
        Stats1Statistic statistic = this.Make(statisticName, cancellation);
        foreach (MillerValue value in values)
        {
            statistic.Ingest(value);
        }

        return statistic.Emit();
    }

    /// <summary>Makes a percentile by its name, whose digits (.NET's shortest that read back the same) lose nothing.</summary>
    private Stats1Statistic MakePercentile(double percentile, CancellationToken cancellation) => this.Make("p" + percentile.ToString("R", CultureInfo.InvariantCulture), cancellation);

    private Stats1Statistic Make(string name, CancellationToken cancellation)
    {
        _ = Stats1Statistic.TryMake(name, settings.Interpolate, out Stats1Statistic? statistic, cancellation);
        return statistic!;
    }
}
