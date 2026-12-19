namespace Snip.Fzf.Render.List;

/// <summary>A stretch of a line's text, in runes (Unicode scalar values) as fzf counts them: <see cref="Start"/> up to, not including, <see cref="End"/>.</summary>
/// <param name="Start">The first rune's index, from zero.</param>
/// <param name="End">The index after the last rune.</param>
public readonly record struct FzfRuneRange(int Start, int End);
