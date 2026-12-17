namespace Snip.RustRegex;

/// <summary>
/// A regular expression the Rust regex crate refuses, found while translating it to .NET's syntax: the
/// regex crate's reason and the spans of the pattern its carets mark.
/// </summary>
public sealed class RegexSyntaxException : FormatException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="reason">The regex crate's reason, such as <c>unrecognized escape sequence</c>.</param>
    /// <param name="spans">The spans of the pattern as given that the regex crate's carets mark.</param>
    public RegexSyntaxException(string reason, IReadOnlyList<Range> spans)
        : base(reason)
    {
        Reason = reason;
        Spans = spans;
    }

    /// <summary>The regex crate's reason.</summary>
    public string Reason { get; }

    /// <summary>The spans of the pattern as given that the regex crate's carets mark, in pattern order.</summary>
    public IReadOnlyList<Range> Spans { get; }

    /// <summary>The exception for one span.</summary>
    /// <param name="reason">The regex crate's reason.</param>
    /// <param name="start">Where the span starts in the pattern.</param>
    /// <param name="length">How many characters it covers.</param>
    internal static RegexSyntaxException At(string reason, int start, int length) =>
        new(reason, [new Range(start, start + length)]);
}
