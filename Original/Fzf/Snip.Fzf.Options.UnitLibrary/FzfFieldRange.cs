namespace Snip.Fzf.Options;

/// <summary>
/// One range of an fzf field index expression (<c>N</c>, <c>-N</c>, <c>BEGIN..END</c>); fields count
/// from 1, negative indexes count from the last field.
/// </summary>
/// <param name="Begin">The first field, or <see langword="null"/> when the range is open at the start.</param>
/// <param name="End">The last field, or <see langword="null"/> when the range is open at the end.</param>
public sealed record FzfFieldRange(int? Begin, int? End);
