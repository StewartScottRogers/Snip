namespace Snip.Eza.Options;

/// <summary>A command line eza refuses: the text it writes to standard error and its exit code.</summary>
/// <param name="errorText">The standard error text, byte for byte.</param>
/// <param name="exitCode">The exit code.</param>
internal sealed class EzaCommandLineException(string errorText, int exitCode) : Exception(errorText)
{
    /// <summary>The standard error text, byte for byte.</summary>
    public string ErrorText { get; } = errorText;

    /// <summary>The exit code.</summary>
    public int ExitCode { get; } = exitCode;
}
