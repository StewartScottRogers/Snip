using Snip.Fzf.Terminal.Ansi;

namespace Snip.Fzf.Filter;

/// <summary>
/// The colours and attributes earlier lines left open where the next line begins, as fzf 0.76.0's <c>lineAnsiState</c> and
/// <c>prevLineAnsiState</c> (<c>src/core.go</c>) carry them under <c>--ansi</c>. Start from <see cref="None"/>.
/// </summary>
/// <param name="AtText">What is set where the line's shown text begins: what the line before left open.</param>
/// <param name="AtFirstField">
/// What is set where the first field of a line of two or more fields begins, with <c>--with-nth</c>. fzf updates this state only
/// after it has split the line, so it is what the line before the previous one left open.
/// </param>
public readonly record struct FzfCarriedColour(FzfAnsiState AtText, FzfAnsiState AtFirstField)
{
    /// <summary>Gets what the first line begins with: nothing.</summary>
    public static FzfCarriedColour None { get; } = new(FzfAnsiState.None, FzfAnsiState.None);

    /// <summary>Returns what is carried into the line after one that shows <paramref name="shown"/>.</summary>
    /// <param name="shown">The line, or its joined <c>--with-nth</c> fields or filled template, colour codes included.</param>
    /// <returns>The state the next line begins with.</returns>
    public FzfCarriedColour After(string shown) => new(AtText.AfterLine(shown), AtText);
}
