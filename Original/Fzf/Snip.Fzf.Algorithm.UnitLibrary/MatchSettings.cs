namespace Snip.Fzf.Algorithm;

/// <summary>How one match runs. The query is given already folded: lower case when <see cref="CaseSensitive"/> is off, normalised when <see cref="Normalize"/> is on.</summary>
/// <param name="Scheme">The scoring scheme (fzf's <c>--scheme</c>).</param>
/// <param name="CaseSensitive">Whether case is significant; when off, text is lowered before comparison.</param>
/// <param name="Normalize">Whether latin letters fold to ASCII (fzf's default; off with <c>--literal</c>).</param>
/// <param name="Forward">Whether the text is searched from its start; fzf searches backward to prefer the match nearest the end.</param>
/// <param name="WithPositions">Whether the result carries the matched positions.</param>
public sealed record MatchSettings(ScoringScheme Scheme, bool CaseSensitive, bool Normalize, bool Forward, bool WithPositions);
