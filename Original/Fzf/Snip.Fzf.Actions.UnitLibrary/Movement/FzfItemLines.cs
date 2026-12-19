namespace Snip.Fzf.Actions.Movement;

/// <summary>How many screen lines one list entry takes, as fzf 0.76.0's <c>numItemLines</c> answers.</summary>
/// <param name="Lines">The lines the entry takes, its <c>--gap</c> lines included.</param>
/// <param name="Overflow">Whether the entry needs more lines than it was allowed.</param>
public readonly record struct FzfItemLines(int Lines, bool Overflow);
