namespace Snip.Ripgrep.Options.Flags;

/// <summary>Where a <see cref="RipgrepPathSource"/> came from.</summary>
public enum RipgrepPathSourceKind
{
    /// <summary>A positional argument: the value is a path.</summary>
    Path,

    /// <summary><c>--in</c>: the value names a file of paths, one per line.</summary>
    InFile,

    /// <summary><c>--in0</c>: the value names a file of NUL-terminated paths.</summary>
    In0File,
}
