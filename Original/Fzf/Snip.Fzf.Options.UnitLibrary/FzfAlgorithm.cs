namespace Snip.Fzf.Options;

/// <summary>fzf's fuzzy matching algorithm, <c>--algo=v1|v2</c>.</summary>
public enum FzfAlgorithm
{
    /// <summary>The optimal algorithm (<c>v2</c>), fzf's default: the highest-scoring placement of the query's characters.</summary>
    V2,

    /// <summary>The faster but not guaranteed to find the optimal result algorithm (<c>v1</c>): the first occurrence, shrunk from the end.</summary>
    V1,
}
