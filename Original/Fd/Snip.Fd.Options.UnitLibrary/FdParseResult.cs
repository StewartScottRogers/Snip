namespace Snip.Fd.Options;

/// <summary>The outcome of parsing an fd command line: the options, or fd's error text and exit code.</summary>
public sealed class FdParseResult
{
    private FdParseResult(FdOptions? options, string errorText, int exitCode)
    {
        Options = options;
        ErrorText = errorText;
        ExitCode = exitCode;
    }

    /// <summary>The parsed options; <see langword="null"/> when parsing failed.</summary>
    public FdOptions? Options { get; }

    /// <summary>The text to write to standard error when parsing failed; empty on success.</summary>
    public string ErrorText { get; }

    /// <summary>The exit code to end with when parsing failed; 0 on success.</summary>
    public int ExitCode { get; }

    /// <summary>A successful parse.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The result.</returns>
    internal static FdParseResult Success(FdOptions options) => new(options, string.Empty, 0);

    /// <summary>A failed parse.</summary>
    /// <param name="errorText">The text for standard error.</param>
    /// <param name="exitCode">The exit code.</param>
    /// <returns>The result.</returns>
    internal static FdParseResult Failure(string errorText, int exitCode) => new(null, errorText, exitCode);
}
