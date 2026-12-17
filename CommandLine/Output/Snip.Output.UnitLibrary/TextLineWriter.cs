namespace Snip.Output;

/// <summary>
/// Writes text results one per line, each ended by the command's terminator: a newline, or a NUL
/// for upstream options such as fd's <c>-0</c> and ripgrep's <c>--null-data</c>.
/// </summary>
/// <param name="output">Standard output.</param>
/// <param name="terminator">The text written after each result.</param>
public sealed class TextLineWriter(TextWriter output, string terminator)
{
    /// <summary>The terminator of a newline-ended result.</summary>
    public const string NewLine = "\n";

    /// <summary>The terminator of a NUL-ended result.</summary>
    public const string Nul = "\0";

    /// <summary>Writes one result and its terminator.</summary>
    /// <param name="text">The result's text.</param>
    /// <param name="cancellation">Cancels the write.</param>
    /// <returns>A task that completes when the result is written.</returns>
    public async Task WriteLineAsync(string text, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(text);
        await output.WriteAsync((text + terminator).AsMemory(), cancellation).ConfigureAwait(false);
    }
}
