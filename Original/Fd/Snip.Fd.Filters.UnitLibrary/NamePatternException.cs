namespace Snip.Fd.Filters;

/// <summary>One of several patterns is not valid. Its message and inner exception say why.</summary>
public sealed class NamePatternException : FormatException
{
    internal NamePatternException(string pattern, FormatException reason)
        : base(reason.Message, reason) =>
        Pattern = pattern;

    /// <summary>The pattern as given.</summary>
    public string Pattern { get; }
}
