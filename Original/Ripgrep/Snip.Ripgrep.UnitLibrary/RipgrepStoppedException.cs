namespace Snip.Ripgrep;

/// <summary>Stops a run before it searches anything: the message goes to standard error and the exit code is 2.</summary>
/// <param name="message">The whole text for standard error, <c>rg: </c> included. It may have several lines.</param>
internal sealed class RipgrepStoppedException(string message) : Exception(message)
{
    /// <summary>Whether the message is one line, so that a line feed in it belongs to a path or an argument it quotes.</summary>
    public bool IsOneLine { get; private init; }

    /// <summary>One of ripgrep's own errors, which are one line each.</summary>
    /// <param name="message">ripgrep's text after <c>rg: </c>.</param>
    public static RipgrepStoppedException FromRipgrep(string message) => new("rg: " + message) { IsOneLine = true };

    /// <summary>Writes the message.</summary>
    /// <param name="error">Standard error.</param>
    public void WriteTo(RipgrepErrorWriter error)
    {
        if (IsOneLine)
        {
            error.WriteLine(Message);
        }
        else
        {
            error.WriteLines(Message);
        }
    }
}
