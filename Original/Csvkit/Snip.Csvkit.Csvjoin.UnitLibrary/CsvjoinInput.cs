using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvjoin;

/// <summary>
/// One file csvjoin opens with <c>_open_input_file</c> (<c>csvkit/cli.py</c> lines 269-294) and agate's
/// <c>from_csv</c> reads (<c>agate/table/from_csv.py</c> lines 56-85): standard input (<c>sys.stdin</c>, one object
/// shared by every <c>-</c> or empty path, closed after its table is read) or a lazily opened file. Lines are read
/// on from where the last read stopped.
/// </summary>
internal sealed class CsvjoinInput
{
    /// <summary>The message of the <c>ValueError</c> CPython raises when a closed file is read (<c>Modules/_io/iobase.c</c>).</summary>
    internal const string ClosedFileMessage = "I/O operation on closed file.";

    /// <summary>The message of the <c>ValueError</c> a closed <c>BufferedReader</c>'s <c>peek</c> raises (<c>Modules/_io/bufferedio.c</c>).</summary>
    internal const string PeekOfClosedFileMessage = "peek of closed file";

    /// <summary>The bytes <c>TextIOWrapper</c> reads from its buffer at a time (<c>_CHUNK_SIZE</c>, <c>Modules/_io/textio.c</c>).</summary>
    internal const int TextChunkBytes = 8192;

    private static readonly Encoding Utf8IgnoringErrors = Encoding.GetEncoding("utf-8", EncoderFallback.ReplacementFallback, new DecoderReplacementFallback(string.Empty));

    private readonly Func<IReadOnlyList<string>> readLines;
    private IReadOnlyList<string>? lines;
    private int position;
    private bool linesWereSkipped;

    private CsvjoinInput(bool isStandardInput, Func<IReadOnlyList<string>> readLines)
    {
        IsStandardInput = isStandardInput;
        this.readLines = readLines;
    }

    /// <summary>Gets a value indicating whether this is standard input (<c>f == sys.stdin</c>).</summary>
    public bool IsStandardInput { get; }

    /// <summary>Gets a value indicating whether <c>close()</c> was called.</summary>
    public bool IsClosed { get; private set; }

    private IReadOnlyList<string> Lines => lines ??= readLines();

    /// <summary>Standard input, read once and shared by every open of it.</summary>
    /// <param name="standardInput">Standard input, already decoded text.</param>
    /// <returns>The input.</returns>
    public static CsvjoinInput StandardInput(TextReader standardInput) =>
        new(true, () => CsvkitInputFile.SplitAfterNewlines(standardInput.ReadToEnd()));

    /// <summary>The file at <paramref name="path"/>, opened when it is first read (<c>LazyFile</c>).</summary>
    /// <param name="path">The path.</param>
    /// <param name="encoding">The <c>-e</c>/<c>--encoding</c> codec name.</param>
    /// <param name="openFile">Opens a file for reading.</param>
    /// <returns>The input.</returns>
    public static CsvjoinInput File(string path, string encoding, Func<string, Stream> openFile) =>
        new(false, () => [.. CsvkitInputFile.Open(path, encoding, TextReader.Null, openFile).Lines]);

    /// <summary><c>from_csv</c>'s <c>skip_lines</c> loop (from_csv.py lines 56-61): reads and drops <paramref name="count"/> lines.</summary>
    /// <param name="count">The <c>-K</c> count; zero or less skips nothing.</param>
    /// <exception cref="PythonException"><c>ValueError</c> when the input is closed.</exception>
    public void SkipLines(BigInteger count)
    {
        for (BigInteger skipped = BigInteger.Zero; skipped < count; skipped++)
        {
            ThrowIfClosed(ClosedFileMessage);
            linesWereSkipped = true;
            if (position == Lines.Count)
            {
                return;
            }

            position++;
        }
    }

    /// <summary><c>f.read()</c> (from_csv.py line 67): the rest of the input, which is then used up.</summary>
    /// <returns>The text.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> when the input is closed.</exception>
    public string ReadAll()
    {
        ThrowIfClosed(ClosedFileMessage);
        string text = string.Concat(Lines.Skip(position));
        position = Lines.Count;
        return text;
    }

    /// <summary>
    /// The sniffing sample of <paramref name="limit"/> characters (from_csv.py lines 69-80), which leaves the input
    /// where it was. A file's is its next characters (<c>f.read(sniff_limit)</c> then <c>f.seek</c>). Standard
    /// input's is <c>f.buffer.peek(sniff_limit)</c> decoded as UTF-8 ignoring errors: the bytes after those
    /// <c>TextIOWrapper</c> has already taken from the buffer, which are whole 8,192-byte chunks once a line was
    /// skipped, so a short input skipped with <c>-K</c> gives an empty sample.
    /// </summary>
    /// <param name="limit">The number of characters (code points).</param>
    /// <returns>The sample.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> when standard input is closed.</exception>
    public string Sample(int limit)
    {
        if (!IsStandardInput)
        {
            return FirstCodePoints(string.Concat(Lines.Skip(position)), limit);
        }

        ThrowIfClosed(PeekOfClosedFileMessage);
        byte[] bytes = Encoding.UTF8.GetBytes(string.Concat(Lines));
        int consumed = linesWereSkipped ? ConsumedBytes(Encoding.UTF8.GetByteCount(string.Concat(Lines.Take(position))), bytes.Length) : 0;
        return FirstCodePoints(Utf8IgnoringErrors.GetString(bytes, consumed, bytes.Length - consumed), limit);
    }

    /// <summary>The lines from where the last read stopped, as <c>csv.reader(f)</c> iterates them.</summary>
    /// <returns>The remaining lines.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> when the input is closed (<c>iter(f)</c>).</exception>
    public IEnumerable<string> RemainingLines()
    {
        ThrowIfClosed(ClosedFileMessage);
        IEnumerable<string> remaining = Lines.Skip(position);
        position = Lines.Count;
        return remaining;
    }

    /// <summary><c>f.close()</c> (csvjoin.py line 82).</summary>
    public void Close() => IsClosed = true;

    /// <summary>The first <paramref name="limit"/> code points of <paramref name="text"/>, as <c>text[:limit]</c> takes them.</summary>
    /// <param name="text">The text.</param>
    /// <param name="limit">The number of code points.</param>
    /// <returns>The start of the text.</returns>
    internal static string FirstCodePoints(string text, int limit)
    {
        int index = 0;
        for (int taken = 0; taken < limit && index < text.Length; taken++)
        {
            index += char.IsSurrogatePair(text, index) ? 2 : 1;
        }

        return text[..index];
    }

    /// <summary>
    /// The bytes <c>TextIOWrapper</c> took to read the skipped lines: whole chunks up to the end of the last one,
    /// at least one chunk, and no more than the input holds.
    /// </summary>
    private static int ConsumedBytes(int skippedBytes, int totalBytes)
    {
        int chunks = Math.Max(1, (skippedBytes + TextChunkBytes - 1) / TextChunkBytes);
        return (int)Math.Min((long)chunks * TextChunkBytes, totalBytes);
    }

    private void ThrowIfClosed(string message)
    {
        if (IsClosed)
        {
            throw new PythonException("ValueError", message);
        }
    }
}
