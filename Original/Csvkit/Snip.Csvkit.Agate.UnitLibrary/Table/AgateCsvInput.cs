using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// The file object agate 1.14.2's <c>Table.from_csv</c> reads (<c>agate/table/from_csv.py</c> lines 56-85; <c>f.read()</c> is <see cref="RemainingLines"/> joined): standard
/// input (<c>f == sys.stdin</c>) or a file, its lines read when first needed and on from where the last read stopped.
/// Closing it makes every later read fail as CPython's does.
/// </summary>
public sealed class AgateCsvInput
{
    /// <summary>The message of the <c>ValueError</c> CPython raises when a closed file is read (<c>Modules/_io/iobase.c</c>).</summary>
    public const string ClosedFileMessage = "I/O operation on closed file.";

    /// <summary>The message of the <c>ValueError</c> a closed <c>BufferedReader</c>'s <c>peek</c> raises (<c>Modules/_io/bufferedio.c</c>).</summary>
    public const string PeekOfClosedFileMessage = "peek of closed file";

    /// <summary>The bytes <c>TextIOWrapper</c> reads from its buffer at a time (<c>_CHUNK_SIZE</c>, <c>Modules/_io/textio.c</c>).</summary>
    public const int TextChunkBytes = 8192;

    private static readonly Encoding Utf8IgnoringErrors = Encoding.GetEncoding("utf-8", EncoderFallback.ReplacementFallback, new DecoderReplacementFallback(string.Empty));

    private readonly Func<IReadOnlyList<string>> readLines;
    private readonly Func<byte[]?>? readBufferBytes;
    private IReadOnlyList<string>? lines;
    private int position;
    private bool linesWereSkipped;

    /// <summary>Creates the input.</summary>
    /// <param name="isStandardInput">Whether this is standard input, whose sniffing sample is a <c>peek</c> of its buffer.</param>
    /// <param name="readLines">Reads every line, each with its line ending; called when the input is first read.</param>
    /// <param name="readBufferBytes">
    /// Gets standard input's bytes before decoding, called after <paramref name="readLines"/>; <see langword="null"/>,
    /// given or returned, when there are none, so the lines' UTF-8 bytes are what the buffer holds.
    /// </param>
    public AgateCsvInput(bool isStandardInput, Func<IReadOnlyList<string>> readLines, Func<byte[]?>? readBufferBytes = null)
    {
        ArgumentNullException.ThrowIfNull(readLines);
        IsStandardInput = isStandardInput;
        this.readLines = readLines;
        this.readBufferBytes = readBufferBytes;
    }

    /// <summary>Gets a value indicating whether this is standard input (<c>f == sys.stdin</c>).</summary>
    public bool IsStandardInput { get; }

    /// <summary>Gets a value indicating whether <c>close()</c> was called.</summary>
    public bool IsClosed { get; private set; }

    private IReadOnlyList<string> Lines => lines ??= readLines();

    /// <summary>An input over lines already read.</summary>
    /// <param name="lines">Every line, each with its line ending.</param>
    /// <param name="isStandardInput">Whether the lines are standard input's.</param>
    /// <param name="bufferBytes">Standard input's bytes before decoding, or <see langword="null"/>.</param>
    /// <returns>The input.</returns>
    public static AgateCsvInput FromLines(IReadOnlyList<string> lines, bool isStandardInput, byte[]? bufferBytes = null) =>
        new(isStandardInput, () => lines, () => bufferBytes);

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

    /// <summary>
    /// The sniffing sample of <paramref name="limit"/> characters (from_csv.py lines 69-80), which leaves the input
    /// where it was. A file's is its next characters (<c>f.read(sniff_limit)</c> then <c>f.seek</c>). Standard
    /// input's is <c>f.buffer.peek(sniff_limit)</c> decoded as UTF-8 ignoring errors: the bytes after those
    /// <c>TextIOWrapper</c> has already taken from the buffer, which are whole 8,192-byte chunks once a line was
    /// skipped, so a short input skipped with <c>-K</c> gives an empty sample.
    /// </summary>
    /// <param name="limit">The number of characters (code points), positive.</param>
    /// <returns>The sample.</returns>
    /// <exception cref="PythonException">
    /// <c>OverflowError</c> for a limit past a C <c>ssize_t</c>, or <c>ValueError</c> when the input is closed.
    /// </exception>
    public string Sample(BigInteger limit)
    {
        int count = ToSsizeT(limit);
        if (!IsStandardInput)
        {
            ThrowIfClosed(ClosedFileMessage);
            return FirstCodePoints(string.Concat(Lines.Skip(position)), count);
        }

        ThrowIfClosed(PeekOfClosedFileMessage);
        IReadOnlyList<string> read = Lines;
        byte[] bytes = readBufferBytes?.Invoke() ?? Encoding.UTF8.GetBytes(string.Concat(read));
        int consumed = linesWereSkipped ? ConsumedBytes(Encoding.UTF8.GetByteCount(string.Concat(Lines.Take(position))), bytes.Length) : 0;
        return FirstCodePoints(Utf8IgnoringErrors.GetString(bytes, consumed, bytes.Length - consumed), count);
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

    /// <summary><c>f.close()</c>.</summary>
    public void Close() => IsClosed = true;

    /// <summary>The first <paramref name="limit"/> code points of <paramref name="text"/>, as <c>text[:limit]</c> takes them.</summary>
    /// <param name="text">The text.</param>
    /// <param name="limit">The number of code points.</param>
    /// <returns>The start of the text.</returns>
    public static string FirstCodePoints(string text, int limit)
    {
        ArgumentNullException.ThrowIfNull(text);
        int index = 0;
        for (int taken = 0; taken < limit && index < text.Length; taken++)
        {
            index += char.IsSurrogatePair(text, index) ? 2 : 1;
        }

        return text[..index];
    }

    /// <summary>
    /// The sample length as CPython takes it (<c>Py_ssize_t</c>): past <see cref="long.MaxValue"/> an
    /// <c>OverflowError</c>; otherwise no more characters than a string can hold.
    /// </summary>
    private static int ToSsizeT(BigInteger limit) =>
        limit > long.MaxValue
            ? throw new PythonException("OverflowError", "Python int too large to convert to C ssize_t")
            : (int)BigInteger.Min(limit, int.MaxValue);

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
