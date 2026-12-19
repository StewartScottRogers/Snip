using Snip.Miller.Dsl.Evaluator.Verbs;
using Snip.Miller.Verbs.Basic;
using Snip.Miller.Verbs.Reshape;
using Snip.Miller.Verbs.Stats;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// Every verb mlr 6.24.0 has (<c>mlr -l</c>, in its order) and the ones snip has ported, from the four
/// <c>Verbs.*</c> libraries and the DSL evaluator.
/// </summary>
internal static class MillerVerbCatalogue
{
    /// <summary>Gets <c>mlr -l</c>'s 74 verb names, measured from mlr 6.24.0, in its order.</summary>
    public static IReadOnlyList<string> MillerVerbNames { get; } =
    [
        "altkv", "bar", "bootstrap", "bootstrap-ci", "case", "cat", "check", "clean-whitespace", "count-distinct", "count",
        "count-similar", "cut", "decimate", "describe", "fill-down", "fill-empty", "filter", "flatten", "format-values",
        "fraction", "gap", "grep", "group-by", "group-like", "gsub", "having-fields", "head", "histogram", "json-parse",
        "json-stringify", "join", "label", "latin1-to-utf8", "least-frequent", "merge-fields", "most-frequent", "nest",
        "nothing", "put", "rank", "regularize", "remove-empty-columns", "rename", "reorder", "repeat", "reshape", "sample",
        "sec2gmtdate", "sec2gmt", "seqgen", "shuffle", "skip-trivial-records", "sort", "sort-within-records", "sparkline",
        "sparsify", "split", "ssub", "stats1", "stats2", "step", "sub", "summary", "surv", "tac", "tail", "tee", "template",
        "top", "utf8-to-latin1", "unflatten", "uniq", "unspace", "unsparsify",
    ];

    /// <summary>Gets the ported verbs by name.</summary>
    public static IReadOnlyDictionary<string, IMillerVerb> Ported { get; } = BuildPorted();

    private static Dictionary<string, IMillerVerb> BuildPorted()
    {
        IEnumerable<IMillerVerb> verbs =
        [
            .. BasicVerbs.All.Select(verb => (IMillerVerb)new BasicVerbAdapter(verb)),
            .. ReshapeVerbCatalogue.Verbs.Select(entry => (IMillerVerb)new ReshapeVerbAdapter(entry)),
            .. StatsVerbCatalogue.Registrations.Select(registration => (IMillerVerb)new StatsVerbAdapter(registration)),
            .. DslVerbs.All.Select(verb => (IMillerVerb)new DslVerbAdapter(verb)),
            new JoinVerbAdapter(),
            new NothingVerb(),
        ];
        return verbs.ToDictionary(verb => verb.Name, StringComparer.Ordinal);
    }
}
