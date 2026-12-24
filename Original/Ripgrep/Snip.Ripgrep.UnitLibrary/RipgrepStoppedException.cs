namespace Snip.Ripgrep;

/// <summary>Stops a run before it searches anything: the message goes to standard error and the exit code is 2.</summary>
/// <param name="message">The whole line for standard error, <c>rg: </c> included.</param>
internal sealed class RipgrepStoppedException(string message) : Exception(message)
{
    /// <summary>One of ripgrep's own errors.</summary>
    /// <param name="message">ripgrep's text after <c>rg: </c>.</param>
    public static RipgrepStoppedException FromRipgrep(string message) => new("rg: " + message);
}
