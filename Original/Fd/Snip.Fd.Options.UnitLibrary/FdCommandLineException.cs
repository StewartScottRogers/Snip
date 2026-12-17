namespace Snip.Fd.Options;

/// <summary>Ends a parse with fd's error text and exit code.</summary>
/// <param name="errorText">The full text for standard error.</param>
/// <param name="exitCode">The exit code.</param>
internal sealed class FdCommandLineException(string errorText, int exitCode) : Exception(errorText)
{
    /// <summary>The full text for standard error.</summary>
    public string ErrorText { get; } = errorText;

    /// <summary>The exit code.</summary>
    public int ExitCode { get; } = exitCode;
}
