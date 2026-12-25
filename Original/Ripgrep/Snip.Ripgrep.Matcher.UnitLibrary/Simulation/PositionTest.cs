using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher.Simulation;

/// <summary>Tells at which places in a text a part that matches no text does match, such as <c>^</c>, <c>\b</c> or <c>(?!\w)</c>.</summary>
/// <param name="written">How the part is written.</param>
/// <param name="options">The options in force there.</param>
internal sealed class PositionTest(string written, RegexOptions options)
{
    private readonly Regex regex = new("\\G(?:" + written + ")", options);

    /// <summary>Whether a place matches.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The place.</param>
    public bool Matches(ReadOnlySpan<char> text, int position) => regex.IsMatch(text, position);
}
