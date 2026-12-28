using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvstack;

/// <summary>
/// One file csvstack opens with <c>_open_input_file</c> (<c>csvkit/cli.py</c> lines 269-294): standard input
/// (<c>sys.stdin</c>, shared by every open of <c>-</c> or an empty path) or a lazily opened file. Lines are read
/// on from where the last read stopped, as <c>readline</c> and <c>csv.reader</c> read a Python text file.
/// Standard input also keeps what CPython's <c>TextIOWrapper</c> keeps: whether its read buffer still holds
/// text (so a second <c>reconfigure</c> fails) and whether it was closed.
/// </summary>
internal sealed class CsvstackInput
{
    /// <summary>
    /// CPython 3.14's <c>_io.TextIOWrapper.reconfigure</c> (<c>Modules/_io/textio.c</c>) after the buffer holds
    /// decoded text: the message of the <c>io.UnsupportedOperation</c> it raises.
    /// </summary>
    internal const string ReconfigureAfterReadMessage = "It is not possible to set the encoding or newline of stream after the first read";

    /// <summary>The message of the <c>ValueError</c> CPython raises when a closed file is read (<c>Modules/_io/iobase.c</c>).</summary>
    internal const string ClosedFileMessage = "I/O operation on closed file.";

    private readonly Func<IEnumerable<string>> readLines;
    private IEnumerator<string>? lines;

    private CsvstackInput(string name, Func<IEnumerable<string>> readLines)
    {
        Name = name;
        this.readLines = readLines;
    }

    /// <summary>Gets the file's <c>name</c>: <c>&lt;stdin&gt;</c> for standard input, else the path as given.</summary>
    public string Name { get; }

    /// <summary>Gets a value indicating whether <c>close()</c> was called.</summary>
    public bool IsClosed { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the read buffer still holds decoded text: the last line read ended
    /// in <c>\n</c>, so the read that found the line did not reach the end of the input.
    /// </summary>
    public bool BufferHoldsText { get; private set; }

    /// <summary>Standard input, read once and shared by every open of it.</summary>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="encoding">The <c>-e</c>/<c>--encoding</c> codec name.</param>
    /// <returns>The input.</returns>
    public static CsvstackInput StandardInput(TextReader standardInput, string encoding) =>
        new("<stdin>", () => CsvkitInputFile.StandardInput(standardInput, encoding).Lines);

    /// <summary>The file at <paramref name="path"/>, opened when its first line is read.</summary>
    /// <param name="path">The path.</param>
    /// <param name="encoding">The <c>-e</c>/<c>--encoding</c> codec name.</param>
    /// <param name="openFile">Opens a file for reading.</param>
    /// <returns>The input.</returns>
    public static CsvstackInput File(string path, string encoding, Func<string, Stream> openFile) =>
        new(path, () => CsvkitInputFile.Open(path, encoding, TextReader.Null, openFile).Lines);

    /// <summary>
    /// <c>sys.stdin.reconfigure(encoding=...)</c>, which <c>_open_input_file</c> calls on each first-pass open of
    /// standard input: it fails once the buffer holds text, and on a closed stream.
    /// </summary>
    /// <exception cref="PythonException"><c>io.UnsupportedOperation</c> or <c>ValueError</c>.</exception>
    public void Reconfigure()
    {
        if (BufferHoldsText)
        {
            throw new PythonException("io.UnsupportedOperation", ReconfigureAfterReadMessage);
        }

        ThrowIfClosed();
    }

    /// <summary>csvstack's <c>_skip_lines</c> (csvstack.py lines 11-20): reads and drops <paramref name="count"/> lines.</summary>
    /// <param name="count">The <c>-K</c> count; zero or less skips nothing.</param>
    /// <exception cref="PythonException"><c>ValueError</c> when a line is read from a closed stream.</exception>
    public void SkipLines(BigInteger count)
    {
        for (BigInteger skipped = BigInteger.Zero; skipped < count; skipped++)
        {
            ThrowIfClosed();
            if (!ReadLine())
            {
                return;
            }
        }
    }

    /// <summary>The lines from where the last read stopped, as <c>csv.reader(f)</c> iterates them.</summary>
    /// <returns>The remaining lines, read as they are enumerated.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> when the stream is closed (<c>iter(f)</c>).</exception>
    public IEnumerable<string> OpenLines()
    {
        ThrowIfClosed();
        return ReadRemaining();
    }

    /// <summary><c>f.close()</c>.</summary>
    public void Close() => IsClosed = true;

    private void ThrowIfClosed()
    {
        if (IsClosed)
        {
            throw new PythonException("ValueError", ClosedFileMessage);
        }
    }

    private bool ReadLine()
    {
        lines ??= readLines().GetEnumerator();
        bool read = lines.MoveNext();
        BufferHoldsText = read && lines.Current.EndsWith('\n');
        return read;
    }

    private IEnumerable<string> ReadRemaining()
    {
        while (ReadLine())
        {
            yield return lines!.Current;
        }
    }
}
