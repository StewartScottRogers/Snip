namespace Snip.Miller.Formats.Abstractions;

/// <summary>What a reader does with an input line that starts with the comment prefix.</summary>
public enum CommentHandling
{
    /// <summary>The line is data (Miller's default).</summary>
    None,

    /// <summary>The line is dropped (<c>--skip-comments</c>, <c>--skip-comments-with</c>).</summary>
    Skip,

    /// <summary>The line goes to standard output as it is, ending in a line feed (<c>--pass-comments</c>, <c>--pass-comments-with</c>).</summary>
    Pass,
}
