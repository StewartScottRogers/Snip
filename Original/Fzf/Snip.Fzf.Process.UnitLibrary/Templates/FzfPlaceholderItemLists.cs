namespace Snip.Fzf.Process.Templates;

/// <summary>
/// The items each kind of placeholder reads, translated from <c>buildPlusList</c> in fzf 0.76.0's
/// <c>src/terminal.go</c> (MIT).
/// </summary>
/// <param name="IsValid">Whether fzf runs a command with these items.</param>
/// <param name="Current">The current item, for <c>{}</c>: none or one.</param>
/// <param name="Selected">The marked items, or the current one when none is marked, for <c>{+}</c>.</param>
/// <param name="Matched">Every matching item, for <c>{*}</c>; read only when the template has the <c>*</c> flag.</param>
internal sealed record FzfPlaceholderItemLists(bool IsValid, IReadOnlyList<IFzfPlaceholderItem> Current, IReadOnlyList<IFzfPlaceholderItem> Selected, IReadOnlyList<IFzfPlaceholderItem> Matched)
{
    /// <summary>No items: fzf's initial command, or a template that cannot run.</summary>
    /// <param name="isValid">Whether fzf runs the command anyway.</param>
    /// <returns>The empty lists.</returns>
    internal static FzfPlaceholderItemLists Empty(bool isValid) => new(isValid, [], [], []);

    /// <summary>The items <paramref name="template"/> reads from <paramref name="state"/>.</summary>
    /// <param name="template">The command template.</param>
    /// <param name="forcePlus">Whether every placeholder reads the marked items, as for <c>accept</c>-like callers.</param>
    /// <param name="state">The finder's state.</param>
    /// <returns>The lists.</returns>
    internal static FzfPlaceholderItemLists For(string template, bool forcePlus, IFzfPlaceholderState state)
    {
        FzfTemplateSummary summary = FzfTemplateSummary.Of(template);
        IFzfPlaceholderItem? current = state.CurrentItem;
        if (!ReadsBeyondCurrentItem(summary, forcePlus, state))
        {
            return current is null ? Empty(false) : new FzfPlaceholderItemLists(true, [current], [current], []);
        }

        // With no match, an item with no text stands in, so {q} and marked items still reach the command.
        current ??= FzfNoItem.Instance;
        IReadOnlyList<IFzfPlaceholderItem> selected = state.SelectedItems.Count == 0 ? [current] : state.SelectedItems;
        return new FzfPlaceholderItemLists(true, [current], selected, summary.Asterisk ? state.MatchedItems : []);
    }

    private static bool ReadsBeyondCurrentItem(FzfTemplateSummary summary, bool forcePlus, IFzfPlaceholderState state) =>
        !summary.HasPlaceholder || summary.ForceUpdate || summary.Asterisk || ((forcePlus || summary.Plus) && state.SelectedItems.Count > 0);
}
