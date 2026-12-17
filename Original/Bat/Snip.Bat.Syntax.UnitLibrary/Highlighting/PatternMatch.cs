using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Highlighting;

/// <summary>The match chosen at the current position, as syntect's <c>RegexMatch</c>.</summary>
/// <param name="Match">The regular expression match.</param>
/// <param name="Pattern">The pattern that matched.</param>
/// <param name="FromWithPrototype">Whether the pattern came from a <c>with_prototype</c>.</param>
/// <param name="WouldLoop">Whether it is a pop that consumes nothing straight after a push that consumed nothing.</param>
internal sealed record PatternMatch(Match Match, LinkedPattern Pattern, bool FromWithPrototype, bool WouldLoop)
{
    /// <summary>Gets the index just past the match.</summary>
    public int End => Match.Index + Match.Length;
}
