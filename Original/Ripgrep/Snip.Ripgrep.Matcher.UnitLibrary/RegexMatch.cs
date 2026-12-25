using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>A match that .NET found.</summary>
/// <param name="match">The match.</param>
/// <param name="groupNumbers">The numbers of the named groups; null when the expression names them itself.</param>
internal sealed class RegexMatch(Match match, IReadOnlyDictionary<string, int>? groupNumbers) : CapturedMatch
{
    /// <inheritdoc/>
    public override MatchSpan Span => new(match.Index, match.Length);

    /// <inheritdoc/>
    public override MatchSpan? FindGroup(string name)
    {
        bool isNumbered = int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || (groupNumbers?.TryGetValue(name, out number) ?? false);
        Group group = isNumbered ? match.Groups[number] : match.Groups[name];
        return group.Success ? new MatchSpan(group.Index, group.Length) : null;
    }
}
