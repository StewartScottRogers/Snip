namespace Snip.Fzf.Actions.Preview;

/// <summary>The horizontal line beside the match counter (<c>--separator</c>).</summary>
/// <param name="HasOwnLine">Whether the counter and separator take a line of their own (the opposite of fzf's <c>noSeparatorLine</c>).</param>
/// <param name="Length">The width of the separator's text, 0 without one (fzf's <c>separatorLength</c>).</param>
public readonly record struct FzfInfoSeparator(bool HasOwnLine, int Length);
