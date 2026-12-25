namespace Snip.Bat.Paging.Content;

/// <summary>
/// The lines bat 0.27.0 prints one at a time (InputReader in src/input.rs), each read only when it is asked for: each keeps
/// its line feed; a UTF-16 line ends only at an encoded line feed on a code-unit boundary.
/// </summary>
public sealed class ContentLines
{
    private const byte LineFeed = 0x0A;
    private const byte Zero = 0x00;

    private readonly BufferedContent content;
    private readonly bool givesPieces;

    private ContentLines(BufferedContent content, bool givesPieces, byte[] firstLine, ContentType? contentType)
    {
        this.content = content;
        this.givesPieces = givesPieces;
        FirstLine = firstLine;
        ContentType = contentType;
    }

    /// <summary>Gets the first line, empty when the input is.</summary>
    public byte[] FirstLine { get; }

    /// <summary>
    /// Gets the content type, or <see langword="null"/> for an empty input. As in bat it comes from what the first read gave, or from the first line
    /// when that is longer, and no more than <see cref="ContentInspector.InspectionLimit"/> bytes of it.
    /// </summary>
    public ContentType? ContentType { get; }

    /// <summary>Reads the first line of an input, and nothing after it that is not there yet.</summary>
    /// <param name="content">The input.</param>
    /// <param name="givesPieces">Whether, after the first line, what has arrived of a line is given without waiting for its end (<c>-u</c>); never of UTF-16.</param>
    /// <returns>The lines.</returns>
    /// <exception cref="InvalidDataException">The line is longer than can be read.</exception>
    public static ContentLines Open(BufferedContent content, bool givesPieces)
    {
        ArgumentNullException.ThrowIfNull(content);
        ReadOnlySpan<byte> arrived = content.Peek();
        byte[] prefix = arrived[..Math.Min(arrived.Length, ContentInspector.InspectionLimit)].ToArray();
        List<byte> line = [];
        if (prefix.Length > 0)
        {
            content.ReadUntil(line, LineFeed);
        }

        ContentType? contentType = ContentInspector.Inspect(line.Count > prefix.Length ? line.ToArray() : prefix);
        if (contentType == Content.ContentType.Utf16LittleEndian)
        {
            ContinueUtf16Line(content, line, Zero, LineFeed);
        }
        else if (contentType == Content.ContentType.Utf16BigEndian && !EndsUtf16Line(line, LineFeed, Zero))
        {
            ContinueUtf16Line(content, line, LineFeed, Zero);
        }

        return new ContentLines(content, givesPieces, [.. line], contentType);
    }

    /// <summary>Reads every line, the first included. Only the first enumeration gives the later lines.</summary>
    /// <returns>The lines, each with its line ending; none for an empty input.</returns>
    /// <exception cref="InvalidDataException">A line is longer than can be read.</exception>
    public IEnumerable<byte[]> Read()
    {
        for (byte[] line = FirstLine; line.Length > 0; line = ReadLine())
        {
            yield return line;
        }
    }

    private byte[] ReadLine()
    {
        List<byte> line = [];
        switch (ContentType)
        {
            case Content.ContentType.Utf16LittleEndian:
                ContinueUtf16Line(content, line, Zero, LineFeed);
                break;
            case Content.ContentType.Utf16BigEndian:
                ContinueUtf16Line(content, line, LineFeed, Zero);
                break;
            default:
                ReadByteLine(line);
                break;
        }

        return [.. line];
    }

    private void ReadByteLine(List<byte> line)
    {
        if (givesPieces)
        {
            content.TakeUntil(line, LineFeed, out _);
        }
        else
        {
            content.ReadUntil(line, LineFeed);
        }
    }

    private static void ContinueUtf16Line(BufferedContent content, List<byte> line, byte readUntil, byte precededBy)
    {
        while (content.ReadUntil(line, readUntil) && !EndsUtf16Line(line, readUntil, precededBy))
        {
        }
    }

    private static bool EndsUtf16Line(List<byte> line, byte last, byte beforeLast)
    {
        return line.Count >= 2 && line.Count % 2 == 0 && line[^2] == beforeLast && line[^1] == last;
    }
}
