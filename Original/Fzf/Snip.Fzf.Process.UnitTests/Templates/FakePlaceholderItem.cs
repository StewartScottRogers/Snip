namespace Snip.Fzf.Process.Templates;

/// <summary>An item whose text is given with and without its ANSI escape sequences.</summary>
internal sealed class FakePlaceholderItem(int index, string text, string? strippedText = null) : IFzfPlaceholderItem
{
    public int Index => index;

    public string AsString(bool stripAnsi) => stripAnsi ? strippedText ?? text : text;
}
