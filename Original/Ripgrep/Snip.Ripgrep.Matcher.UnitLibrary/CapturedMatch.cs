using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>One match and what its capture groups matched.</summary>
public sealed class CapturedMatch
{
    private readonly Match match;

    internal CapturedMatch(Match match) => this.match = match;

    /// <summary>Where the whole match lies.</summary>
    public MatchSpan Span => new(match.Index, match.Length);

    /// <summary>Where a group last matched; null when there is no such group or it took no part in the match.</summary>
    /// <param name="name">The group's name, or its number, counted in the order the groups open; 0 is the whole match.</param>
    public MatchSpan? FindGroup(string name)
    {
        Group group = int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? match.Groups[number] : match.Groups[name];
        return group.Success ? new MatchSpan(group.Index, group.Length) : null;
    }
}
