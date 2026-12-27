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

    /// <summary>
    /// Gets a value indicating whether this is an error also where rg would search the file as it is, as for a decompressor that is
    /// missing: the program is there and Snip will not start it (ADR-0480), so searching the compressed bytes would give a wrong result.
    /// </summary>
    public bool IsAlwaysAnError { get; init; }
}
