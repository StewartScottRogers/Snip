namespace Snip.Miller.Options;

/// <summary>How Miller treats comment lines in its input.</summary>
public enum MillerCommentHandling
{
    /// <summary>Comment lines are data (the default).</summary>
    CommentsAreData,

    /// <summary>Comment lines are dropped (<c>--skip-comments</c>).</summary>
    SkipComments,

    /// <summary>Comment lines are written straight to standard output (<c>--pass-comments</c>).</summary>
    PassComments,
}
