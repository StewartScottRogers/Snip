namespace Snip.Ripgrep.Options.Flags;

/// <summary>What a search prints per file, set by the last output-mode flag.</summary>
public enum RipgrepSearchMode
{
    /// <summary>Matching lines (the default).</summary>
    Standard,

    /// <summary><c>-c/--count</c>: the number of matching lines per file.</summary>
    Count,

    /// <summary><c>--count-matches</c>: the number of matches per file.</summary>
    CountMatches,

    /// <summary><c>-l/--files-with-matches</c>: the paths of files with a match.</summary>
    FilesWithMatches,

    /// <summary><c>--files-without-match</c>: the paths of files without a match.</summary>
    FilesWithoutMatch,

    /// <summary><c>--json</c>: JSON Lines messages.</summary>
    Json,
}
