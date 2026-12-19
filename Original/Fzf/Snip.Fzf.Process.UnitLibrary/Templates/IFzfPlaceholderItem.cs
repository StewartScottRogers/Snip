namespace Snip.Fzf.Process.Templates;

/// <summary>One input line as fzf's placeholders see it: its index and its text (fzf's <c>Item</c>).</summary>
public interface IFzfPlaceholderItem
{
    /// <summary>Gets the zero-based ordinal index of the line in the input, which <c>{n}</c> inserts.</summary>
    int Index { get; }

    /// <summary>The line's text as read, as fzf's <c>Item.AsString</c>.</summary>
    /// <param name="stripAnsi">Whether ANSI escape sequences are removed (fzf's <c>--ansi</c>).</param>
    /// <returns>The text.</returns>
    string AsString(bool stripAnsi);
}
