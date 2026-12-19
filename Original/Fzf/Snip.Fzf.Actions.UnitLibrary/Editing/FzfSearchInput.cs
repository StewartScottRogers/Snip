using Snip.Fzf.Session.Editing;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// The text the matcher searches, which <c>search(...)</c> can set apart from the query (fzf 0.76.0's
/// <c>inputOverride</c>). The override searches even while searching is off, and lasts until an edit changes the
/// query's text: an edit before <c>search(...)</c> in the same list keeps it, one after drops it. Measured on fzf
/// 0.76.0 (2026-12-18, input <c>apple</c>, <c>banana</c>, <c>cherry</c>): with <c>--disabled</c>,
/// <c>search(ch)</c> lists <c>cherry</c> and a later <c>clear-query</c> or a typed <c>a</c> still lists it (the
/// matcher keeps the last query searched); <c>search(ch)+put(a)</c> lists <c>apple</c>, <c>put(a)+search(ch)</c>
/// lists <c>cherry</c>; without <c>--disabled</c>, query <c>an</c>, <c>search(ch)</c> then Left still lists
/// <c>cherry</c>, and Backspace lists <c>apple</c>.
/// </summary>
/// <param name="editor">The query.</param>
public sealed class FzfSearchInput(FzfQueryEditor editor)
{
    private readonly FzfQueryEditor editor = editor ?? throw new ArgumentNullException(nameof(editor));
    private string? overrideText;
    private int overrideChangeCount;

    /// <summary>The text <c>search(...)</c> set, or <see langword="null"/> when none is in force.</summary>
    public string? OverrideText => overrideText is not null && overrideChangeCount == editor.ChangeCount ? overrideText : null;

    /// <summary>fzf's <c>search(...)</c>: searches <paramref name="text"/> in place of the query until the query changes.</summary>
    /// <param name="text">The text to search.</param>
    public void Override(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        overrideText = text;
        overrideChangeCount = editor.ChangeCount;
    }

    /// <summary>What the matcher searches now.</summary>
    /// <param name="searchDisabled">Whether searching is off (<c>--disabled</c>, <c>disable-search</c>).</param>
    /// <returns>The override, searched even when searching is off, or else the query.</returns>
    public FzfSearchQuery Read(bool searchDisabled) =>
        OverrideText is string text ? new FzfSearchQuery(text, SearchPaused: false) : new FzfSearchQuery(editor.Text, searchDisabled);
}
