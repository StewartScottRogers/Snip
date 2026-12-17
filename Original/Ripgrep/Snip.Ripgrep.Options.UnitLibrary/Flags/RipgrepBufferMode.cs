namespace Snip.Ripgrep.Options.Flags;

/// <summary>How standard output is buffered, set by <c>--line-buffered</c> and <c>--block-buffered</c>.</summary>
public enum RipgrepBufferMode
{
    /// <summary>Line buffering on a terminal, block buffering otherwise (the default, and what either negation restores).</summary>
    Auto,

    /// <summary><c>--line-buffered</c>.</summary>
    Line,

    /// <summary><c>--block-buffered</c>.</summary>
    Block,
}
