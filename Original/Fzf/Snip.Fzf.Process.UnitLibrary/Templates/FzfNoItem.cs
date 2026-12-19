namespace Snip.Fzf.Process.Templates;

/// <summary>fzf's <c>minItem</c>: the empty item that stands in for the current one when nothing matches.</summary>
internal sealed class FzfNoItem : IFzfPlaceholderItem
{
    private FzfNoItem()
    {
    }

    /// <summary>Gets the one instance.</summary>
    internal static FzfNoItem Instance { get; } = new();

    /// <inheritdoc/>
    public int Index => int.MinValue;

    /// <inheritdoc/>
    public string AsString(bool stripAnsi) => string.Empty;
}
