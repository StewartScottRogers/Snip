using System.Globalization;

namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>A match that <see cref="Pcre2Machine"/> found.</summary>
/// <param name="span">Where it lies.</param>
/// <param name="captured">What each group captured, the first group's first.</param>
/// <param name="groupNumbers">The numbers of the named groups.</param>
internal sealed class Pcre2BacktrackingMatch(MatchSpan span, IReadOnlyList<MatchSpan?> captured, IReadOnlyDictionary<string, int> groupNumbers) : CapturedMatch
{
    /// <inheritdoc/>
    public override MatchSpan Span { get; } = span;

    /// <inheritdoc/>
    public override MatchSpan? FindGroup(string name)
    {
        if (!int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out int number) && !groupNumbers.TryGetValue(name, out number))
        {
            return null;
        }

        if (number == 0)
        {
            return Span;
        }

        return number <= captured.Count ? captured[number - 1] : null;
    }
}
