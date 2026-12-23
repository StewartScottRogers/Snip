using Snip.Miller.Verbs.Stats.Stats1;

namespace Snip.Miller.Verbs.BootstrapCi;

/// <summary>mlr 6.24.0's <c>bootstrap-ci</c>: its flags, its usage and its catalogue entry (<c>pkg/transformers/bootstrap_ci.go</c>).</summary>
internal static class BootstrapCiVerb
{
    private const string Name = "bootstrap-ci";

    private const string Usage =
        "Usage: mlr bootstrap-ci [options]\n" +
        "Computes bootstrap confidence intervals for statistics of given fields,\n" +
        "accumulated across the input record stream: values are resampled with\n" +
        "replacement many times, the statistic is computed on each resample, and the\n" +
        "confidence interval is taken from percentiles of the resampled statistics.\n" +
        "For each value field and statistic, outputs the full-data statistic in\n" +
        "{field}_{stat}, along with confidence-interval endpoints in {field}_{stat}_lo\n" +
        "and {field}_{stat}_hi. Use mlr --seed for reproducible results.\n" +
        "See also mlr bootstrap and mlr stats1.\n" +
        "Options:\n" +
        "-a {mean,...} Names of statistics to bootstrap: one or more of the listed\n" +
        "              values, as in mlr stats1 -a. Also accepts median (same as p50) and\n" +
        "              percentiles p{n} for n in 0..100. Defaults to mean.\n" +
        "-f {a,b,c}    Value-field names on which to compute statistics. Required.\n" +
        "-g {d,e,f}    Optional group-by-field names.\n" +
        "-n {n}        Number of bootstrap resamples. Must be positive. Defaults to 1000.\n" +
        "-c {level}    Confidence level, strictly between 0 and 1. Defaults to 0.95.\n" +
        "-i            Use interpolated percentiles, like R's type=7, for percentile\n" +
        "              statistics as well as for the confidence-interval endpoints;\n" +
        "              default like type=1.\n" +
        "-h|--help     Show this message.\n" +
        "Example: mlr --seed 12345 bootstrap-ci -f x,y\n" +
        "Example: mlr --seed 12345 bootstrap-ci -a mean,median -f x -g shape -n 5000 -c 0.99\n";

    private static readonly Dictionary<string, VerbFlagHandler<BootstrapCiSettings>> Flags = new(StringComparer.Ordinal)
    {
        ["-a"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.StatisticNames = names),
        ["-f"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.ValueFieldNames = names),
        ["-g"] = (settings, flag, cursor) => cursor.TakeNames(flag, names => settings.GroupByFieldNames = names),
        ["-n"] = (settings, _, cursor) => cursor.TakeInt(value => settings.ResampleCount = value),
        ["-c"] = (settings, _, cursor) => cursor.TakeFloat(value => settings.ConfidenceLevel = value),
        ["-i"] = (settings, _, _) =>
        {
            settings.Interpolate = true;
            return null;
        },
    };

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        BootstrapCiSettings settings = new();
        return VerbFlagLoop.Run(cursor, settings, Flags, Usage)
            ?? CheckValues(cursor, settings)
            ?? VerbParseResult.Parsed(cursor.Index, surroundings => Construct(settings, surroundings.RandomDraws));
    }

    /// <summary>Checks what mlr checks in its first pass. A confidence level of <c>nan</c> passes, as in mlr.</summary>
    private static VerbParseResult? CheckValues(VerbArgumentCursor cursor, BootstrapCiSettings settings)
    {
        if (settings.ValueFieldNames.Count == 0)
        {
            return cursor.Error("-f option is required");
        }

        if (settings.ResampleCount <= 0)
        {
            return cursor.Error($"-n argument must be positive; got {settings.ResampleCount}");
        }

        return settings.ConfidenceLevel is <= 0.0 or >= 1.0
            ? cursor.Error($"-c argument must be strictly between 0 and 1; got {GoFloatVerbV.Format(settings.ConfidenceLevel)}")
            : null;
    }

    private static BootstrapCiTransformer Construct(BootstrapCiSettings settings, IVerbRandomDraws draws)
    {
        string? unknown = settings.StatisticNames.FirstOrDefault(name => !Stats1Statistic.IsKnown(name));
        return unknown is null
            ? new BootstrapCiTransformer(settings, draws)
            : throw new VerbStoppedException($"mlr {Name}: accumulator \"{unknown}\" not found\n");
    }
}
