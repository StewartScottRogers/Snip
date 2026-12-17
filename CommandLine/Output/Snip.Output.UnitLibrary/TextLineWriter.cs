namespace Snip.Output;

/// <summary>
/// Writes text results, each followed by the same terminator on every platform, unlike
/// <see cref="TextWriter.WriteLine(string?)"/>, whose line ending is the platform's.
/// </summary>
/// <param name="output">Where the lines go. The caller keeps ownership and flushes it.</param>
/// <param name="terminator">The character written after each line: a line feed, or NUL for options such as fd's <c>-0</c>.</param>
public sealed class TextLineWriter(TextWriter output, char terminator = '\n')
{
    private readonly TextWriter _output = output ?? throw new ArgumentNullException(nameof(output));

    /// <summary>Writes one line and its terminator.</summary>
    /// <param name="line">The text of the line, written unchanged.</param>
    public void Write(ReadOnlySpan<char> line)
    {
        _output.Write(line);
        _output.Write(terminator);
    }
}
