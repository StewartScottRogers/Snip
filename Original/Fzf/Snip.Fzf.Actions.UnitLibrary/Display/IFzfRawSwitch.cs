using Snip.Fzf.Session.Matching;

namespace Snip.Fzf.Actions.Display;

/// <summary>Raw mode (<c>--raw</c>), in which the list holds every item and not only the matches, and the two lists it switches between.</summary>
public interface IFzfRawSwitch
{
    /// <summary>Gets or sets a value indicating whether raw mode is on.</summary>
    bool IsRaw { get; set; }

    /// <summary>Gets the last search's matches: the list outside raw mode (fzf's <c>resultMerger</c>).</summary>
    FzfMatchResult Matches { get; }

    /// <summary>Gets every item the empty query lists: the list in raw mode (fzf's <c>passMerger</c>).</summary>
    FzfMatchResult AllItems { get; }
}
