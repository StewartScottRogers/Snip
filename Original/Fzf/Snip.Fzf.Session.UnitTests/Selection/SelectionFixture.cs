using System.Text;
using Snip.Fzf.Filter;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;

namespace Snip.Fzf.Session.Selection;

/// <summary>Builds result lists over named items for the selection tests.</summary>
internal sealed class SelectionFixture
{
    private readonly FzfSessionItem[] items;

    /// <summary>Initializes a new instance of the <see cref="SelectionFixture"/> class; each line becomes the item with its position as index.</summary>
    public SelectionFixture(params string[] lines) =>
        items = [.. lines.Select((line, index) => FzfSessionItem.Create(index, Encoding.UTF8.GetBytes(line), new FzfFilterSettings()))];

    /// <summary>The item read as <paramref name="line"/>.</summary>
    public FzfSessionItem Item(string line) => items.Single(item => item.OriginalText == line);

    /// <summary>A result listing the named items in the order given ('|' between them), ranked unless <paramref name="isSorted"/> says not.</summary>
    public FzfMatchResult Result(string order, bool isSorted = true, bool isFinal = true, FzfRevision revision = default, int firstKeptIndex = 0) => new(
        [.. order.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(line => FzfMatchedItem.Unranked(Item(line)))],
        string.Empty,
        items.Length,
        isSorted,
        isFinal,
        revision,
        firstKeptIndex);
}
