using Snip.Fzf.Process.Templates;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Terminal.Ansi;

namespace Snip.Fzf.Finder.Loop;

/// <summary>What the placeholders of a command (<c>{}</c>, <c>{+}</c>, <c>{q}</c>) stand for in the finder's state as it is now.</summary>
/// <param name="session">The finder's state.</param>
internal sealed class FzfFinderPlaceholderState(FzfFinderSession session) : IFzfPlaceholderState
{
    /// <inheritdoc/>
    public string Query => session.Query.Query;

    /// <inheritdoc/>
    public string Prompt => session.Display.Look.Input.Prompt;

    /// <inheritdoc/>
    public string LastActionName => session.Dispatcher.LastActionName;

    /// <inheritdoc/>
    public IFzfPlaceholderItem? CurrentItem => session.Selection.Current is { } current ? new Item(current.Item) : null;

    /// <inheritdoc/>
    public IReadOnlyList<IFzfPlaceholderItem> SelectedItems => [.. session.Selection.Marks.Select(item => new Item(item))];

    /// <inheritdoc/>
    public IReadOnlyList<IFzfPlaceholderItem> MatchedItems => [.. session.Selection.Results.Items.Select(matched => new Item(matched.Item))];

    private sealed class Item(FzfSessionItem item) : IFzfPlaceholderItem
    {
        public int Index => item.Index;

        public string AsString(bool stripAnsi) => stripAnsi ? FzfAnsiEscapes.Strip(item.OriginalText) : item.OriginalText;
    }
}
