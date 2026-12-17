namespace Snip.Fzf.Query;

/// <summary>The fuzzy match algorithm fzf's <c>--algo</c> selects.</summary>
public enum FzfFuzzyAlgorithm
{
    /// <summary>fzf's optimal algorithm, <c>--algo=v2</c> (the default).</summary>
    V2,

    /// <summary>fzf's faster, greedy algorithm, <c>--algo=v1</c>.</summary>
    V1,
}
