namespace Snip.Fzf.Query;

/// <summary>One term of an fzf query, as fzf 0.76.0's <c>term</c>.</summary>
/// <param name="Kind">How the term matches.</param>
/// <param name="Inverse">Whether the term excludes the candidates it matches (<c>!term</c>).</param>
/// <param name="Text">The term's text with its operators removed, lower-cased unless <paramref name="CaseSensitive"/>.</param>
/// <param name="Alternative">The text's canonical decomposition (NFD) when it differs and the query was normalised; tried when <paramref name="Text"/> does not match.</param>
/// <param name="CaseSensitive">Whether the term matches case-sensitively.</param>
/// <param name="Normalize">Whether Latin letters in the candidate are folded to their base letters before matching.</param>
public sealed record FzfQueryTerm(FzfQueryTermKind Kind, bool Inverse, string Text, string? Alternative, bool CaseSensitive, bool Normalize);
