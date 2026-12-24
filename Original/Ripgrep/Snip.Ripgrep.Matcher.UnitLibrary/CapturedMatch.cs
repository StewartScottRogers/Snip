using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>One match and what its capture groups matched.</summary>
public sealed class CapturedMatch
{
    private readonly Match match;
    private readonly IReadOnlyDictionary<string, int>? groupNumbers;

    internal CapturedMatch(Match match, IReadOnlyDictionary<string, int>? groupNumbers) => (this.match, this.groupNumbers) = (match, groupNumbers);

    /// <summary>Where the whole match lies.</summary>
    public MatchSpan Span => new(match.Index, match.Length);

    /// <summary>Where a group last matched; null when there is no such group or it took no part in the match.</summary>
    /// <param name="name">The group's name, or its number, counted in the order the groups open; 0 is the whole match.</param>
    public MatchSpan? FindGroup(string name)
    {
        bool isNumbered = int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || (groupNumbers?.TryGetValue(name, out number) ?? false);
        Group group = isNumbered ? match.Groups[number] : match.Groups[name];
        return group.Success ? new MatchSpan(group.Index, group.Length) : null;
    }
}
