using Snip.Fzf.Actions.Display;
using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// What the list holds: the matches of the last search, or under <c>--raw</c> every item with the matches among them
/// (fzf 0.76.0's <c>resultMerger</c>, <c>passMerger</c> and <c>matchMap</c> in <c>src/terminal.go</c>, MIT).
/// </summary>
/// <param name="candidates">Every item.</param>
/// <param name="display">Holds whether raw mode is on, since the list is drawn otherwise in it.</param>
internal sealed class FzfFinderList(FzfCandidates candidates, FzfFinderDisplay display) : IFzfRawList, IFzfRawSwitch
{
    private FzfItemSnapshot items = candidates.WithExcluded;
    private Dictionary<int, FzfMatchedItem>? matchesByIndex;
    private FzfMatchResult? allItems;

    /// <inheritdoc cref="IFzfRawSwitch.IsRaw"/>
    public bool IsRaw
    {
        get => display.Look.List.Raw;
        set => display.Look = display.Look with { List = display.Look.List with { Raw = value } };
    }

    /// <inheritdoc/>
    public FzfMatchResult Matches { get; private set; } = FzfMatchResult.Empty;

    /// <inheritdoc/>
    public FzfMatchResult AllItems => allItems ??= Matches with
    {
        Items = [.. items.ListedWithoutQuery().Select(item => MatchesByIndex.GetValueOrDefault(item.Index) ?? FzfMatchedItem.Unranked(item))],
        IsSorted = false,
        Matches = Matches,
    };

    /// <inheritdoc/>
    public FzfMatchedItem? BestMatch => Matches.Items.Count == 0 ? null : Matches.Items[0];

    private Dictionary<int, FzfMatchedItem> MatchesByIndex => matchesByIndex ??= Matches.Items.ToDictionary(matched => matched.Index);

    /// <inheritdoc/>
    public bool IsMatch(int itemIndex) => MatchesByIndex.ContainsKey(itemIndex);

    /// <summary>Takes a search's matches.</summary>
    /// <param name="matches">The matches.</param>
    /// <returns>What the list shows of them.</returns>
    public FzfMatchResult Receive(FzfMatchResult matches)
    {
        items = candidates.WithExcluded;
        Matches = matches;
        matchesByIndex = null;
        allItems = null;
        return IsRaw ? AllItems : matches;
    }
}
