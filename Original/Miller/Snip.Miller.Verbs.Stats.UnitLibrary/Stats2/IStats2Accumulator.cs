using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>One bivariate statistic over pairs of values, as mlr 6.24.0's stats2 keeps it.</summary>
internal interface IStats2Accumulator
{
    /// <summary>Takes one pair.</summary>
    /// <param name="x">The first field's value.</param>
    /// <param name="y">The second field's value.</param>
    void Ingest(double x, double y);

    /// <summary>Puts the statistic's fields into a record.</summary>
    /// <param name="record">The record.</param>
    void Populate(MillerMap record);

    /// <summary>Puts the fitted value for one pair into its record (<c>--fit</c>); a statistic with no fit does nothing.</summary>
    /// <param name="x">The first field's value.</param>
    /// <param name="record">The record.</param>
    void Fit(double x, MillerMap record);
}
