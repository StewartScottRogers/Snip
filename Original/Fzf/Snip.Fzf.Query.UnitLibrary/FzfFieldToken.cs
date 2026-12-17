namespace Snip.Fzf.Query;

/// <summary>A field of a candidate, as fzf's <c>Token</c>.</summary>
/// <param name="Text">The field's text.</param>
/// <param name="PrefixLength">The number of runes in the candidate before the field.</param>
internal sealed record FzfFieldToken(string Text, int PrefixLength);
