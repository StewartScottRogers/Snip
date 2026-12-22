using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Transform;

/// <summary>An item a placeholder inserts.</summary>
internal sealed record FakePlaceholderItem(int Index, string Text) : IFzfPlaceholderItem
{
    public string AsString(bool stripAnsi) => Text;
}
