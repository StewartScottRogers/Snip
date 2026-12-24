namespace Snip.Ripgrep;

/// <summary>
/// Writes ripgrep's messages to standard error and remembers whether one of them makes the exit code 2.
/// Any number of threads may call it at once.
/// </summary>
/// <param name="error">Standard error.</param>
/// <param name="showsErrors">Whether errors are written; <c>--no-messages</c> turns them off.</param>
/// <param name="showsIgnoreErrors">Whether problems in ignore files are written too; <c>--no-ignore-messages</c> turns them off.</param>
internal sealed class RipgrepMessages(TextWriter error, bool showsErrors, bool showsIgnoreErrors)
{
    private readonly Lock writing = new();
    private volatile bool hasFailed;

    /// <summary>Whether an error was reported, written or not.</summary>
    public bool HasFailed => hasFailed;

    /// <summary>Reports an error that makes the exit code 2 and lets the search go on.</summary>
    /// <param name="message">The text after <c>rg: </c>.</param>
    public void ReportError(string message)
    {
        hasFailed = true;
        Write(message, showsErrors);
    }

    /// <summary>Reports a problem in an ignore file that leaves the exit code as it is.</summary>
    /// <param name="message">The text after <c>rg: </c>.</param>
    public void ReportIgnoreFileProblem(string message) => Write(message, showsErrors && showsIgnoreErrors);

    /// <summary>Writes a log message, which no option but <c>--debug</c> and <c>--trace</c> turns on or off.</summary>
    /// <param name="message">The text after <c>rg: </c>.</param>
    public void Log(string message) => Write(message, isShown: true);

    private void Write(string message, bool isShown)
    {
        if (isShown)
        {
            lock (writing)
            {
                error.Write("rg: " + message + "\n");
            }
        }
    }
}
