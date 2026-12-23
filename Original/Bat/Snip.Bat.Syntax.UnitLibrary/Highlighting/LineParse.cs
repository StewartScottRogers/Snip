using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Highlighting;

/// <summary>The state of parsing one line: the position reached, the search cache and the changes found so far.</summary>
/// <param name="line">The line, with its line ending.</param>
internal sealed class LineParse(string line)
{
    /// <summary>Gets the line.</summary>
    public string Line { get; } = line;

    /// <summary>Gets or sets the position the next search starts at.</summary>
    public int Start { get; set; }

    /// <summary>Gets or sets the position of the last push that consumed nothing.</summary>
    public int NonConsumingPushPosition { get; set; }

    /// <summary>Gets or sets the stack depth after the last push that consumed nothing.</summary>
    public int NonConsumingPushDepth { get; set; }

    /// <summary>Gets or sets how many matches in a row have consumed nothing.</summary>
    public int MatchesConsumingNothing { get; set; }

    /// <summary>Gets each pattern's last search result on this line: the match, or <see langword="null"/> when it found none.</summary>
    public Dictionary<LinkedPattern, Match?> SearchCache { get; } = new(ReferenceEqualityComparer.Instance);

    /// <summary>Gets the scope stack changes found so far.</summary>
    public List<ScopeStackChange> Changes { get; } = [];
}
