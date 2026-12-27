namespace Snip.Fd.Filters;

/// <summary>A pattern that fd's regex engine would compile to more than its size limit. It is refused before anything compiles it (ADR-0486).</summary>
public sealed class RegexSizeException : FormatException
{
    /// <summary>The most bytes fd lets a compiled pattern take: the regex crate's own default.</summary>
    internal const int SizeLimit = 10 * 1024 * 1024;

    internal RegexSizeException()
        : base($"Compiled regex exceeds size limit of {SizeLimit} bytes.")
    {
    }
}
