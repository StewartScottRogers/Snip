namespace Snip.Ripgrep.Matcher;

/// <summary>One match and what its capture groups matched.</summary>
public abstract class CapturedMatch
{
    private protected CapturedMatch()
    {
    }

    /// <summary>Where the whole match lies.</summary>
    public abstract MatchSpan Span { get; }

    /// <summary>Where a group last matched; null when there is no such group or it took no part in the match.</summary>
    /// <param name="name">The group's name, or its number, counted in the order the groups open; 0 is the whole match.</param>
    public abstract MatchSpan? FindGroup(string name);
}
