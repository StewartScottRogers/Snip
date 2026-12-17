namespace Snip.Fzf.Query;

/// <summary>How one term of an fzf query matches a candidate, as fzf 0.76.0's <c>termType</c>.</summary>
public enum FzfQueryTermKind
{
    /// <summary>The term's characters in order, gaps allowed (a plain term).</summary>
    Fuzzy,

    /// <summary>The term as a substring (<c>'term</c>, a plain term under <c>--exact</c>, or <c>!term</c>).</summary>
    Exact,

    /// <summary>The term as a substring that starts and ends at word boundaries (<c>'term'</c>).</summary>
    ExactBoundary,

    /// <summary>The term at the start of the candidate (<c>^term</c>).</summary>
    Prefix,

    /// <summary>The term at the end of the candidate (<c>term$</c>).</summary>
    Suffix,

    /// <summary>The term as the whole candidate (<c>^term$</c>).</summary>
    Equal,
}
