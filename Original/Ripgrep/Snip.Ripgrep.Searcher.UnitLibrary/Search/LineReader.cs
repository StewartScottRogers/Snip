namespace Snip.Ripgrep.Searcher.Search;

/// <summary>
/// Reads lines from the bytes searched one buffer at a time, as ripgrep's line buffer does, and looks for a NUL in each read. How much
/// is read at once decides which lines are searched before a NUL is found, so the buffer keeps and grows as ripgrep's does (ADR-0340).
/// </summary>
/// <param name="input">The bytes searched.</param>
/// <param name="terminator">The byte that ends a line.</param>
/// <param name="options">What a NUL byte does, where it is looked for, and how many bytes one read asks for.</param>
internal sealed class LineReader(Stream input, byte terminator, SearcherOptions options)
{
    private const int GrowthFactor = 3;

    private readonly List<ReadLine> lines = [];
    private byte[] buffer = new byte[options.BufferCapacity];
    private long bufferOffset;
    private int taken;
    private int end;
    private bool hasRead;

    /// <summary>The lines the last <see cref="Fill"/> completed.</summary>
    internal IReadOnlyList<ReadLine> Lines => lines;

    /// <summary>The offset of the first NUL byte; null while none was found.</summary>
    internal long? BinaryOffset { get; private set; }

    /// <summary>The offset after the last of <see cref="Lines"/>.</summary>
    internal long LinesEnd => bufferOffset + taken;

    /// <summary>How far ripgrep says it has searched when <see cref="Fill"/> gave nothing more: to the end, or, when a NUL byte ended the search, to where its buffer begins.</summary>
    internal long SearchedEnd => StopsAtBinary ? bufferOffset : bufferOffset + end;

    private bool StopsAtBinary => BinaryOffset is not null && options.BinaryDetection == BinaryDetection.Quit;

    /// <summary>Reads until a line is complete. In <see cref="BinaryDetection.Quit"/> mode nothing follows a NUL.</summary>
    /// <param name="keepFrom">The offset from which ripgrep keeps the lines read before, for context; past them when it keeps none.</param>
    /// <returns>Whether there are lines.</returns>
    internal bool Fill(long keepFrom)
    {
        Discard((int)Math.Min(keepFrom - bufferOffset, taken));
        lines.Clear();
        int read;
        while ((read = Read()) > 0)
        {
            FindBinary(read);
            if (StopsAtBinary)
            {
                return false;
            }

            ConvertNul(read);
            TakeCompleteLines(read);
            if (lines.Count > 0)
            {
                return true;
            }
        }

        return TakeRest();
    }

    private void Discard(int count)
    {
        Array.Copy(buffer, count, buffer, 0, end - count);
        bufferOffset += count;
        taken -= count;
        end -= count;
    }

    private int Read()
    {
        if (end == buffer.Length)
        {
            Array.Resize(ref buffer, buffer.Length * GrowthFactor);
        }

        int read = input.Read(buffer, end, buffer.Length - end);
        end += read;
        return read;
    }

    private void FindBinary(int read)
    {
        bool looks = options.BinaryDetection != BinaryDetection.None && BinaryOffset is null && !(hasRead && options.DetectBinaryInFirstBufferOnly);
        hasRead = true;
        int nul = looks ? Array.IndexOf(buffer, (byte)0, end - read, read) : -1;
        if (nul >= 0)
        {
            BinaryOffset = bufferOffset + nul;
        }
    }

    private void ConvertNul(int read)
    {
        if (options.BinaryDetection == BinaryDetection.Convert && !options.DetectBinaryInFirstBufferOnly)
        {
            buffer.AsSpan(end - read, read).Replace((byte)0, terminator);
        }
    }

    private void TakeCompleteLines(int read)
    {
        // What was read before holds no terminator, so a long line is looked through once.
        int searchFrom = end - read;
        int lineEnd;
        while ((lineEnd = Array.IndexOf(buffer, terminator, searchFrom, end - searchFrom)) >= 0)
        {
            searchFrom = lineEnd + 1;
            TakeLine(searchFrom);
        }
    }

    private bool TakeRest()
    {
        if (taken < end)
        {
            TakeLine(end);
        }

        return lines.Count > 0;
    }

    private void TakeLine(int lineEnd)
    {
        // A mapped file is one buffer.
        bool startsBuffer = options.DetectBinaryInFirstBufferOnly ? bufferOffset + taken == 0 : taken == 0;
        lines.Add(new ReadLine(buffer[taken..lineEnd], bufferOffset + taken) { StartsBuffer = startsBuffer });
        taken = lineEnd;
    }
}
