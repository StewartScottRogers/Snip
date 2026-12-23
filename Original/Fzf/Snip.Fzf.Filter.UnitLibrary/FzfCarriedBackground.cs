namespace Snip.Fzf.Filter;

/// <summary>
/// Whether a background colour an earlier line left open is still set where the next line begins, as fzf 0.76.0's
/// <c>lineAnsiState</c> and <c>prevLineAnsiState</c> (<c>src/core.go</c>) carry it under <c>--ansi</c> with <c>--with-nth</c>.
/// </summary>
/// <param name="AtText">Whether it is set where the line's <c>--with-nth</c> text begins: what the line before left open.</param>
/// <param name="AtFirstField">
/// Whether it is set where the first field of a line of two or more fields begins. fzf updates this state only after it
/// has split the line, so it is what the line before the previous one left open.
/// </param>
internal readonly record struct FzfCarriedBackground(bool AtText, bool AtFirstField)
{
    /// <summary>Returns what is carried into the line after one whose <c>--with-nth</c> text is <paramref name="chosen"/>.</summary>
    /// <param name="chosen">The joined fields or filled template, colour codes included.</param>
    /// <returns>The state the next line begins with.</returns>
    public FzfCarriedBackground After(string chosen) => new(FzfAnsiCodes.BackgroundAtEnd(chosen, AtText), AtText);
}
