namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>A pattern in PCRE2's syntax, read into its parts. All that PCRE2 refuses has been refused.</summary>
/// <param name="Root">The whole pattern.</param>
/// <param name="GroupNumbers">The numbers of the named groups.</param>
/// <param name="Lengths">How much text its parts match.</param>
/// <param name="MatchStartGroup">The number of the group that holds where <c>\K</c> was last passed; 0 when there is none.</param>
internal sealed record Pcre2Pattern(Pcre2Node Root, IReadOnlyDictionary<string, int> GroupNumbers, Pcre2Lengths Lengths, int MatchStartGroup)
{
    /// <summary>How many numbers its groups have.</summary>
    public int GroupCount { get; init; }

    /// <summary>Whether .NET cannot match it as PCRE2 does, so that it is matched by backtracking through its parts.</summary>
    public bool NeedsBacktracking { get; init; }

    /// <summary>Reads a pattern.</summary>
    /// <param name="pattern">The whole pattern PCRE2 is given.</param>
    /// <param name="flags">The settings it starts with.</param>
    /// <exception cref="RipgrepPatternException">PCRE2 refuses it, or it needs what snip search does not have.</exception>
    public static Pcre2Pattern Read(string pattern, Pcre2Flags flags)
    {
        Pcre2Cursor cursor = new(pattern);
        Pcre2GroupTable groups = new(cursor);
        Pcre2Checks checks = new(cursor, groups);
        Pcre2Node root = new Pcre2PatternReader(cursor, groups, checks).Read(flags);
        Pcre2Lengths lengths = checks.Run(root);
        return new Pcre2Pattern(root, groups.Names, lengths, checks.MatchStartGroup)
        {
            GroupCount = groups.Count,
            NeedsBacktracking = checks.NeedsBacktracking,
        };
    }
}
