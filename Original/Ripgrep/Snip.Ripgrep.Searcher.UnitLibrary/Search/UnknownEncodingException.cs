namespace Snip.Ripgrep.Searcher.Search;

/// <summary>Thrown when <c>-E/--encoding</c> names no encoding ripgrep knows.</summary>
public sealed class UnknownEncodingException : Exception
{
    /// <summary>Creates the exception for <paramref name="label"/>, exactly as it was given.</summary>
    /// <param name="label">The label that names no encoding.</param>
    public UnknownEncodingException(string label)
        : base("grep config error: unknown encoding: " + label) => ErrorText = Message;

    /// <summary>ripgrep 16.0.0's text, which it prints after <c>rg: error parsing flag -E: </c>.</summary>
    public string ErrorText { get; }
}
