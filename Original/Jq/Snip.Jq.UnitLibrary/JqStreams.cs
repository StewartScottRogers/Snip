namespace Snip.Jq;

/// <summary>
/// jq's standard output and standard error. Everything is written with LF line ends; in text mode (jq-1.8.2's Windows
/// build without <c>-b</c>) each LF reaches the stream as CR LF, a lone CR staying as it is.
/// </summary>
/// <param name="output">Standard output.</param>
/// <param name="error">Standard error.</param>
/// <param name="textMode">Whether LF becomes CR LF.</param>
internal sealed class JqStreams(TextWriter output, TextWriter error, bool textMode)
{
    /// <summary>Writes to standard output.</summary>
    /// <param name="text">The text, line ends as LF.</param>
    public void WriteOutput(string text) => output.Write(Translate(text));

    /// <summary>Writes to standard error.</summary>
    /// <param name="text">The text, line ends as LF.</param>
    public void WriteError(string text) => error.Write(Translate(text));

    /// <summary>Flushes standard output, as <c>--unbuffered</c> does after each result.</summary>
    public void FlushOutput() => output.Flush();

    private string Translate(string text) => textMode ? text.Replace("\n", "\r\n", StringComparison.Ordinal) : text;
}
