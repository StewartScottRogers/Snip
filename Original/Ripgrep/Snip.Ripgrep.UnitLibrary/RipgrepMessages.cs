namespace Snip.Ripgrep;

/// <summary>
/// Writes ripgrep's messages to standard error and remembers whether one of them makes the exit code 2.
/// Any number of threads may call it at once.
/// </summary>
/// <param name="error">Standard error.</param>
/// <param name="showsErrors">Whether errors are written; <c>--no-messages</c> turns them off.</param>
/// <param name="showsIgnoreErrors">Whether problems in ignore files are written too; <c>--no-ignore-messages</c> turns them off.</param>
internal sealed class RipgrepMessages(RipgrepErrorWriter error, bool showsErrors, bool showsIgnoreErrors)
{
    private const string Prefix = "rg: ";

    private readonly Lock writing = new();
    private volatile bool hasFailed;

    /// <summary>Whether an error was reported, written or not.</summary>
    public bool HasFailed => hasFailed;

    /// <summary>A path, or a message of one line, as a message of several lines quotes it.</summary>
    /// <param name="line">The path or the message.</param>
    public string Quotable(string line) => error.Quotable(line);

    /// <summary>Reports an error of one line that makes the exit code 2 and lets the search go on.</summary>
    /// <param name="line">The text after <c>rg: </c>.</param>
    public void ReportError(string line) => ReportErrorLines(error.Quotable(line));

    /// <summary>Reports an error of several lines that makes the exit code 2 and lets the search go on.</summary>
    /// <param name="lines">The text after <c>rg: </c>, with <see cref="Quotable"/> applied to each path in it.</param>
    public void ReportErrorLines(string lines)
    {
        hasFailed = true;
        Write(lines, showsErrors);
    }

    /// <summary>Reports an error that makes the exit code 2 and is written even under <c>--no-messages</c>, as one that ends the run is.</summary>
    /// <param name="line">The text after <c>rg: </c>.</param>
    public void ReportUnsilenceableError(string line)
    {
        hasFailed = true;
        Write(line, isShown: true);
    }

    /// <summary>Reports problems in ignore files, each on a line, that leave the exit code as it is.</summary>
    /// <param name="lines">The text after <c>rg: </c>, with <see cref="Quotable"/> applied to each line.</param>
    public void ReportIgnoreFileProblems(string lines) => Write(lines, showsErrors && showsIgnoreErrors);

    /// <summary>Writes a log message, which no option but <c>--debug</c> and <c>--trace</c> turns on or off.</summary>
    /// <param name="lines">The text after <c>rg: </c>, with <see cref="Quotable"/> applied to each path in it.</param>
    public void Log(string lines) => Write(lines, isShown: true);

    private void Write(string lines, bool isShown)
    {
        if (isShown)
        {
            lock (writing)
            {
                error.WriteLines(Prefix + lines);
            }
        }
    }
}
