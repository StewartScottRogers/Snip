using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>A match that .NET found.</summary>
/// <param name="match">The match.</param>
/// <param name="groupNumbers">The numbers of the named groups; null when the expression names them itself.</param>
/// <param name="matchStartGroup">
/// The group that holds where <c>\K</c> was passed, which is where the match starts and no group of the pattern's; 0 when there is none.
/// </param>
internal sealed class RegexMatch(Match match, IReadOnlyDictionary<string, int>? groupNumbers, int matchStartGroup = 0) : CapturedMatch
{
    /// <inheritdoc/>
    public override MatchSpan Span
    {
        get
        {
            int start = matchStartGroup > 0 && match.Groups[matchStartGroup].Success ? match.Groups[matchStartGroup].Index : match.Index;
            return new(start, match.Index + match.Length - start);
        }
    }

    /// <inheritdoc/>
    public override MatchSpan? FindGroup(string name) => NumberOf(name) is int number ? FindNumbered(number) : SpanOf(match.Groups[name]);

    private static MatchSpan? SpanOf(Group group) => group.Success ? new MatchSpan(group.Index, group.Length) : null;

    private int? NumberOf(string name)
    {
        bool isNumbered = int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || (groupNumbers?.TryGetValue(name, out number) ?? false);
        return isNumbered ? number : null;
    }

    // Group 0 is the match as it is said to be, and the group for \K is none of the pattern's.
    private MatchSpan? FindNumbered(int number)
    {
        if (number == 0)
        {
            return Span;
        }

        return number == matchStartGroup ? null : SpanOf(match.Groups[number]);
    }
}
