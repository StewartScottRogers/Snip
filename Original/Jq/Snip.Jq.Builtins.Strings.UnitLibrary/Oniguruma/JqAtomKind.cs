namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// What the last piece of a pattern being translated is, as far as a quantifier after it is concerned.
/// </summary>
internal enum JqAtomKind
{
    /// <summary>Nothing a quantifier can follow: the start, an alternation bar, a group's opening.</summary>
    None,

    /// <summary>An atom a quantifier can follow.</summary>
    Quantifiable,

    /// <summary>An atom already quantified, which a second quantifier quantifies again.</summary>
    Quantified,

    /// <summary>An anchor or look-around, which Oniguruma will not quantify.</summary>
    Unquantifiable,
}
