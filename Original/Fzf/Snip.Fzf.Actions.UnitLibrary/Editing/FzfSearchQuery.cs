namespace Snip.Fzf.Actions.Editing;

/// <summary>What the matcher is asked to search, as fzf 0.76.0's <c>Terminal.Input</c> returns it.</summary>
/// <param name="Text">The text to search.</param>
/// <param name="SearchPaused">
/// Whether searching is off (<c>--disabled</c>, <c>disable-search</c>), so the matcher keeps the last query it searched.
/// </param>
public sealed record FzfSearchQuery(string Text, bool SearchPaused);
