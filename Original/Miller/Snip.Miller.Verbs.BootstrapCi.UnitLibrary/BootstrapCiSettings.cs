namespace Snip.Miller.Verbs.BootstrapCi;

/// <summary>What the flags of <c>bootstrap-ci</c> say, starting from mlr's defaults.</summary>
internal sealed class BootstrapCiSettings
{
    /// <summary>Gets or sets the names of the statistics, as <c>stats1 -a</c> takes them (<c>-a</c>).</summary>
    public IReadOnlyList<string> StatisticNames { get; set; } = ["mean"];

    /// <summary>Gets or sets the names of the fields whose values are resampled (<c>-f</c>).</summary>
    public IReadOnlyList<string> ValueFieldNames { get; set; } = [];

    /// <summary>Gets or sets the group-by field names (<c>-g</c>); with none, every record is in one group.</summary>
    public IReadOnlyList<string> GroupByFieldNames { get; set; } = [];

    /// <summary>Gets or sets how many resamples each interval is taken from (<c>-n</c>).</summary>
    public long ResampleCount { get; set; } = 1000;

    /// <summary>Gets or sets the confidence level, between 0 and 1 (<c>-c</c>).</summary>
    public double ConfidenceLevel { get; set; } = 0.95;

    /// <summary>Gets or sets a value indicating whether percentiles interpolate, those of the statistics and the interval's ends alike (<c>-i</c>).</summary>
    public bool Interpolate { get; set; }
}
