namespace Snip.Fzf.Query;

/// <summary>An fzf query parsed into its term sets, as fzf 0.76.0's <c>Pattern</c>, ready to match candidates.</summary>
public sealed class FzfQuery
{
    private readonly FzfQuerySettings settings;

    private FzfQuery(FzfQuerySettings settings, IReadOnlyList<IReadOnlyList<FzfQueryTerm>> termSets)
    {
        this.settings = settings;
        this.TermSets = termSets;
    }

    /// <summary>Gets the term sets: a candidate matches when every set does, and a set matches when one of its terms does.</summary>
    public IReadOnlyList<IReadOnlyList<FzfQueryTerm>> TermSets { get; }

    /// <summary>Gets a value indicating whether the query has no term, so every candidate matches with score 0.</summary>
    public bool IsEmpty => this.TermSets.Count == 0;

    /// <summary>Parses a query: under the extended syntax into its term sets, under <c>--no-extended</c> into one term.</summary>
    /// <param name="query">The query as typed.</param>
    /// <param name="settings">How the query is parsed and matched.</param>
    /// <returns>The parsed query.</returns>
    public static FzfQuery Parse(string query, FzfQuerySettings settings)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(settings);
        IReadOnlyList<IReadOnlyList<FzfQueryTerm>> termSets = settings.Extended
            ? FzfQueryTermParser.ParseExtended(FzfQueryTermParser.TrimExtended(query), settings.Fuzzy, settings.CaseMode, settings.Normalize)
            : FzfQueryTermParser.ParseBasic(query, settings.Fuzzy, settings.CaseMode, settings.Normalize);
        return new FzfQuery(settings, termSets);
    }

    /// <summary>Matches a candidate against the query.</summary>
    /// <param name="candidate">The candidate line.</param>
    /// <returns>The total score, one offset per term set and the positions when asked for, or <see langword="null"/> when the candidate does not match.</returns>
    public FzfQueryMatch? Match(string candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        return FzfQueryMatcher.Match(this.TermSets, candidate, this.settings);
    }
}
