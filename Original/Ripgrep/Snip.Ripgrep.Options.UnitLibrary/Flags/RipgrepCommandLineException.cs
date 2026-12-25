namespace Snip.Ripgrep.Options.Flags;

/// <summary>The command line cannot be parsed; the message is ripgrep's error line after <c>rg: </c>.</summary>
/// <param name="message">ripgrep's error text.</param>
internal sealed class RipgrepCommandLineException(string message) : Exception(message)
{
    /// <summary>The line of advice ripgrep writes after the message; <see langword="null"/> for none.</summary>
    public string? Advice { get; init; }
}
