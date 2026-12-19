namespace Snip.Fzf.Process.Templates;

/// <summary>What fzf's placeholders read from the finder at the moment a command is expanded; the finder implements it.</summary>
public interface IFzfPlaceholderState
{
    /// <summary>Gets the query, which <c>{q}</c> and <c>{fzf:query}</c> insert.</summary>
    string Query { get; }

    /// <summary>Gets the prompt, which <c>{fzf:prompt}</c> inserts.</summary>
    string Prompt { get; }

    /// <summary>Gets the name of the last action run (such as <c>position</c>), which <c>{fzf:action}</c> inserts unquoted.</summary>
    string LastActionName { get; }

    /// <summary>Gets the item under the cursor, or <see langword="null"/> when nothing matches.</summary>
    IFzfPlaceholderItem? CurrentItem { get; }

    /// <summary>Gets the marked items in the order they were marked, which <c>{+}</c> inserts.</summary>
    IReadOnlyList<IFzfPlaceholderItem> SelectedItems { get; }

    /// <summary>Gets every item matching the query, in the list's order, which <c>{*}</c> inserts.</summary>
    IReadOnlyList<IFzfPlaceholderItem> MatchedItems { get; }
}
