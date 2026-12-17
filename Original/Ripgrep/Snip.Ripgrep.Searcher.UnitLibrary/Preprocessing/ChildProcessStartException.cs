namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>A child process could not start. The message is the operating system's error as Rust shows it, such as <c>No such file or directory (os error 2)</c>.</summary>
public sealed class ChildProcessStartException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">The operating system's error.</param>
    public ChildProcessStartException(string message)
        : base(message)
    {
    }
}
