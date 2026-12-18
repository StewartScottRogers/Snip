using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>Matches field names against regexes, as stats1's <c>--fr</c>, <c>--fx</c>, <c>--gr</c> and <c>--gx</c> and merge-fields' <c>-r</c> and <c>-c</c> do.</summary>
/// <param name="regexes">The compiled regexes.</param>
/// <param name="invert">Whether a name matches when no regex matches it (<c>--fx</c>, <c>--gx</c>).</param>
internal sealed class FieldNameMatcher(IReadOnlyList<Regex> regexes, bool invert)
{
    /// <summary>Gets the compiled regexes, in the order given.</summary>
    public IReadOnlyList<Regex> Regexes => regexes;

    /// <summary>Tells whether a field name is selected.</summary>
    /// <param name="fieldName">The field name.</param>
    /// <returns><see langword="true"/> when selected.</returns>
    public bool Matches(string fieldName) => regexes.Any(regex => regex.IsMatch(fieldName)) != invert;
}
