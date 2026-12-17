namespace Snip.Ripgrep.Options.Flags;

/// <summary>Where a <see cref="RipgrepPatternSource"/> came from.</summary>
public enum RipgrepPatternSourceKind
{
    /// <summary><c>-e/--regexp</c>: the value is a pattern.</summary>
    Regexp,

    /// <summary><c>-f/--file</c>: the value names a file of patterns, one per line.</summary>
    File,
}
