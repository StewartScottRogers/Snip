namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>A <c>--pre</c> preprocessor could not start, or a preprocessor or decompressor exited with a failure. The message is ripgrep's, without its <c>rg: &lt;path&gt;: </c> prefix; ripgrep then ends with exit code 2.</summary>
public sealed class ChildProcessFailedException : IOException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">Ripgrep's message.</param>
    public ChildProcessFailedException(string message)
        : base(message)
    {
    }
}
