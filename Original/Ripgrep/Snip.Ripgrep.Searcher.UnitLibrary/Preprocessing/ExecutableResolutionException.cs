namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>On Windows, the <c>--pre</c> program is not on <c>PATH</c>: ripgrep reports the message, such as <c>nosuchprog: could not find executable in PATH</c>, before searching anything and ends with exit code 2.</summary>
public sealed class ExecutableResolutionException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">Ripgrep's message, without its <c>rg: </c> prefix.</param>
    public ExecutableResolutionException(string message)
        : base(message)
    {
    }
}
