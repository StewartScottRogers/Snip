namespace Snip.Ripgrep.Options.Flags;

/// <summary>What <c>--sort</c> and <c>--sortr</c> order results by.</summary>
public enum RipgrepSortKey
{
    /// <summary><c>none</c>: no sorting, results in the order the parallel search finds them.</summary>
    None,

    /// <summary><c>path</c>: by file path.</summary>
    Path,

    /// <summary><c>modified</c>: by last modified time.</summary>
    Modified,

    /// <summary><c>accessed</c>: by last accessed time.</summary>
    Accessed,

    /// <summary><c>created</c>: by creation time.</summary>
    Created,
}
