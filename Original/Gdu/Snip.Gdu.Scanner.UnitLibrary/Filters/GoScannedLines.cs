using Snip.UnixPaths;

namespace Snip.Gdu.Scanner.Filters;

/// <summary>
/// Reads a stream's lines as Go's <c>bufio.Scanner</c> does: a line ends at a line feed only, and one that is not at its end
/// within the scanner's 64 KiB buffer is refused, a file's last line as well. Never holds more of the stream than that.
/// </summary>
/// <param name="stream">The stream.</param>
internal sealed class GoScannedLines(Stream stream)
{
    /// <summary>The size of Go's buffer, its <c>bufio.MaxScanTokenSize</c>: the longest line is a byte shorter, a carriage return counted.</summary>
    public const int BufferSize = 64 * 1024;

    private readonly byte[] buffer = new byte[BufferSize];
    private int start;
    private int end;
    private bool isAtEnd;

    /// <summary>Reads the next line.</summary>
    /// <param name="line">Its text without the line feed, as <see cref="PathBytes"/> holds bytes that are not UTF-8; empty when there is none.</param>
    /// <returns>Whether there was one.</returns>
    /// <exception cref="ScanFilterException">The line is too long; the message is Go's.</exception>
    /// <exception cref="IOException">The stream cannot be read.</exception>
    public bool TryRead(out string line)
    {
        int length = FindLength();
        line = PathBytes.TextOf(buffer.AsSpan(start, length));
        bool isLine = start + length < end || length > 0;
        start = Math.Min(start + length + 1, end);
        return isLine;
    }

    // Up to the next line feed, or to the end of the stream.
    private int FindLength()
    {
        int searched = 0;
        while (true)
        {
            int found = buffer.AsSpan(start + searched, end - start - searched).IndexOf((byte)'\n');
            if (found >= 0)
            {
                return searched + found;
            }

            searched = end - start;
            if (isAtEnd)
            {
                return searched;
            }

            ReadMore();
        }
    }

    private void ReadMore()
    {
        if (end - start == BufferSize)
        {
            throw new ScanFilterException("bufio.Scanner: token too long");
        }

        buffer.AsSpan(start, end - start).CopyTo(buffer);
        end -= start;
        start = 0;
        int read = stream.Read(buffer, end, BufferSize - end);
        end += read;
        isAtEnd = read == 0;
    }
}
