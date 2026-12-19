namespace Snip.Fzf.Actions.Selection;

/// <summary>The search switches of <c>toggle-sort</c> and the <c>*-search</c> actions, which the finder keeps.</summary>
public interface IFzfSearchSwitches
{
    /// <summary>Gets or sets a value indicating whether matches are ranked (<c>--no-sort</c> turns it off).</summary>
    bool IsSorted { get; set; }

    /// <summary>Gets or sets a value indicating whether typing leaves the results alone (<c>--disabled</c>).</summary>
    bool IsSearchPaused { get; set; }

    /// <summary>Searches again with the current settings and query, as fzf does when an action sets its <c>changed</c> flag.</summary>
    void SearchAgain();
}
