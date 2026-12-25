using System.Diagnostics.CodeAnalysis;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>
/// One statistic that <c>stats1 -a</c> names, for verbs in other libraries that compute the same
/// ones (ADR-0233). It counts every value it is given, empty ones too: <c>stats1</c> and
/// <c>bootstrap-ci</c> leave empty values out before this point (<c>stats1</c> except for
/// <c>null_count</c>), and <c>summary</c> does not.
/// </summary>
public sealed class Stats1Statistic
{
    private readonly IStats1Accumulator accumulator;

    private Stats1Statistic(IStats1Accumulator accumulator) => this.accumulator = accumulator;

    /// <summary>Tells whether <c>stats1 -a</c> knows a name.</summary>
    /// <param name="name">The name, such as <c>mean</c>, <c>median</c> or <c>p25.2</c>.</param>
    /// <returns><see langword="true"/> for a listed name, <c>median</c>, or <c>p{n}</c> with n from 0 to 100.</returns>
    public static bool IsKnown(string name) => Stats1AccumulatorFactory.IsKnown(name);

    /// <summary>Makes a statistic that has taken no values and shares none with any other.</summary>
    /// <param name="name">The name, as for <see cref="IsKnown"/>.</param>
    /// <param name="interpolate">Whether a percentile interpolates, as with <c>stats1 -i</c>; other statistics ignore it.</param>
    /// <param name="statistic">The statistic, or <see langword="null"/> when the name is unknown.</param>
    /// <param name="cancellation">Stops the sort a percentile needs when <see cref="Emit"/> asks for it.</param>
    /// <returns><see langword="true"/> when the name is known.</returns>
    public static bool TryMake(string name, bool interpolate, [NotNullWhen(true)] out Stats1Statistic? statistic, CancellationToken cancellation = default)
    {
        // A factory of its own keeps percentiles from sharing values, which the factory does by group and field.
        statistic = IsKnown(name)
            ? new Stats1Statistic(new Stats1AccumulatorFactory().Make(name, string.Empty, string.Empty, interpolate, cancellation))
            : null;
        return statistic is not null;
    }

    /// <summary>Takes one value.</summary>
    /// <param name="value">The value; an empty one counts too.</param>
    public void Ingest(MillerValue value) => this.accumulator.Ingest(value);

    /// <summary>Gives the statistic over the values taken so far; more can be taken afterwards.</summary>
    /// <returns>The statistic; empty where the values taken do not give one.</returns>
    public MillerValue Emit() => this.accumulator.Emit();
}
