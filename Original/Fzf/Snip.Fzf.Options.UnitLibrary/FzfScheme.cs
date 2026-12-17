namespace Snip.Fzf.Options;

/// <summary>fzf's scoring scheme, <c>--scheme=default|path|history</c>.</summary>
public enum FzfScheme
{
    /// <summary>The default scheme.</summary>
    Default,

    /// <summary>The path scheme, which favours matches in the file name.</summary>
    Path,

    /// <summary>The history scheme, which leaves out the length tiebreak.</summary>
    History,
}
