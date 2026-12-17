namespace Snip.Fzf.Query;

/// <summary>Where one term set matched in a candidate, in runes, as fzf's <c>Offset</c>.</summary>
/// <param name="Start">The first rune of the match.</param>
/// <param name="End">One past the last rune of the match.</param>
public readonly record struct FzfQueryOffset(int Start, int End);
