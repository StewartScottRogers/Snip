namespace Snip.Ripgrep.Searcher.Search;

/// <summary>Reads lines from the bytes searched one buffer at a time, as ripgrep's line buffer does, and looks for a NUL in each read.</summary>
internal sealed class LineReader
{
    private readonly Stream input;
    private readonly byte terminator;
    private readonly BinaryDetection binaryDetection;
    private readonly bool detectInFirstBufferOnly;
    private byte[] buffer;
    private int start;
    private int end;
    private long bufferOffset;
    private bool firstRead = true;
    private bool binaryFound;

    /// <summary>Creates a reader over <paramref name="input"/>.</summary>
    /// <param name="input">The bytes searched.</param>
    /// <param name="terminator">The byte that ends a line.</param>
    /// <param name="binaryDetection">What a NUL byte does.</param>
    /// <param name="detectInFirstBufferOnly">Look for a NUL only in the first read, and never convert one.</param>
    /// <param name="capacity">How many bytes one read asks for.</param>
    internal LineReader(Stream input, byte terminator, BinaryDetection binaryDetection, bool detectInFirstBufferOnly, int capacity)
    {
        this.input = input;
        this.terminator = terminator;
        this.binaryDetection = binaryDetection;
        this.detectInFirstBufferOnly = detectInFirstBufferOnly;
        buffer = new byte[capacity];
    }

    /// <summary>Reads every line, with the first NUL byte where the read that found it falls; in <see cref="BinaryDetection.Quit"/> mode nothing follows the NUL.</summary>
    /// <returns>The lines and the NUL, in order.</returns>
    internal IEnumerable<ReadLine> ReadLines()
    {
        while (true)
        {
            foreach (ReadLine line in TakeCompleteLines())
            {
                yield return line;
            }

            int read = Fill();
            if (read == 0)
            {
                break;
            }

            if (FindBinary(read) is { } nul)
            {
                yield return nul;
                if (binaryDetection == BinaryDetection.Quit)
                {
                    yield break;
                }
            }

            ConvertNul(read);
        }

        if (start < end)
        {
            yield return new ReadLine(buffer[start..end], bufferOffset + start);
        }
    }

    private List<ReadLine> TakeCompleteLines()
    {
        List<ReadLine> lines = [];
        int lineEnd;
        while ((lineEnd = Array.IndexOf(buffer, terminator, start, end - start)) >= 0)
        {
            lines.Add(new ReadLine(buffer[start..(lineEnd + 1)], bufferOffset + start));
            start = lineEnd + 1;
        }

        return lines;
    }

    private int Fill()
    {
        Array.Copy(buffer, start, buffer, 0, end - start);
        bufferOffset += start;
        end -= start;
        start = 0;
        if (end == buffer.Length)
        {
            Array.Resize(ref buffer, buffer.Length * 2);
        }

        int read = input.Read(buffer, end, buffer.Length - end);
        end += read;
        return read;
    }

    private ReadLine? FindBinary(int read)
    {
        bool looks = binaryDetection != BinaryDetection.None && !binaryFound && (firstRead || !detectInFirstBufferOnly);
        firstRead = false;
        int nul = looks ? Array.IndexOf(buffer, (byte)0, end - read, read) : -1;
        binaryFound |= nul >= 0;
        return nul >= 0 ? new ReadLine(null, bufferOffset + nul) : null;
    }

    private void ConvertNul(int read)
    {
        if (binaryDetection == BinaryDetection.Convert && !detectInFirstBufferOnly)
        {
            buffer.AsSpan(end - read, read).Replace((byte)0, terminator);
        }
    }
}
