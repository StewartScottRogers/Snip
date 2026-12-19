using Snip.Fzf.Session.Matching;

namespace Snip.Fzf.Actions.Movement;

/// <summary>A raw-mode view whose matches are the items containing a text, the best the first of them in the list.</summary>
internal sealed class FakeRawList(Func<FzfMatchResult> results) : IFzfRawList
{
    public bool IsRaw { get; set; }

    public string Query { get; set; } = string.Empty;

    public FzfMatchedItem? BestMatch => results().Items.FirstOrDefault(entry => IsMatch(entry.Index));

    public bool IsMatch(int itemIndex) =>
        Query.Length > 0 && results().Items.Single(entry => entry.Index == itemIndex).Item.OriginalText.Contains(Query, StringComparison.Ordinal);
}
