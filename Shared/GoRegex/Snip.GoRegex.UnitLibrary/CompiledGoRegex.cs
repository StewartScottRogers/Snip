using System.Text.RegularExpressions;

namespace Snip.GoRegex;

/// <summary>
/// A regular expression in the syntax of Go's <c>regexp</c> package, behind .NET's own <see cref="Regex"/> type: it accepts
/// and refuses what Go does, finds Go's leftmost-first match and Go's groups, and takes time in proportion to the text.
/// </summary>
/// <remarks>.NET's options and its replacement patterns do not apply. An empty match right after the match before it, which Go's <c>FindAll</c> leaves out, is given here as by any <see cref="Regex"/>.</remarks>
public sealed class CompiledGoRegex : Regex
{
    private readonly IReadOnlyList<string> _groupNames;

    /// <summary>Initializes a new instance of the <see cref="CompiledGoRegex"/> class.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="version">The Go release whose rules apply.</param>
    /// <exception cref="GoRegexSyntaxException">Go refuses the pattern; the message is Go's.</exception>
    public CompiledGoRegex(string pattern, GoRegexVersion version)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        GoRegexParser parser = new(pattern, version);
        GoRegexNode parsed = parser.Parse();
        _groupNames = parser.GroupNames;
        this.pattern = pattern;
        capsize = _groupNames.Count;
        factory = new GoRegexRunnerFactory(GoRegexCompiler.Compile(parsed, capsize));
    }

    /// <summary>Gives a named group's text as Go's <c>Regexp.Expand</c> finds it: the first group of the name that took part, since Go lets several share one.</summary>
    /// <param name="match">A match of this regular expression.</param>
    /// <param name="name">The name.</param>
    /// <returns>The text, or an empty string.</returns>
    public string NamedGroupValue(Match match, string name)
    {
        ArgumentNullException.ThrowIfNull(match);
        return Enumerable.Range(1, _groupNames.Count - 1)
            .Where(number => _groupNames[number] == name)
            .Select(number => match.Groups[number])
            .FirstOrDefault(group => group.Success)?.Value ?? string.Empty;
    }
}
