namespace Snip.Bat.Paging.Content;

/// <summary>
/// Splits an input into the lines bat 0.27.0 prints one at a time (InputReader in src/input.rs): each line
/// keeps its line feed; a UTF-16 line ends only at an encoded line feed on a code-unit boundary.
/// </summary>
public static class ContentLines
{
    private const byte LineFeed = 0x0A;
    private const byte Zero = 0x00;

    /// <summary>
    /// Splits <paramref name="content"/> into lines.
    /// </summary>
    /// <param name="content">The whole input.</param>
    /// <param name="contentType">The type <see cref="ContentInspector.Inspect"/> gave the input.</param>
    /// <returns>The lines, each with its line ending; none for an empty input.</returns>
    public static IReadOnlyList<byte[]> Split(ReadOnlySpan<byte> content, ContentType? contentType)
    {
        List<byte[]> lines = [];
        int position = 0;
        while (position < content.Length)
        {
            List<byte> line = lines.Count == 0
                ? ReadFirstLine(content, ref position, contentType)
                : ReadLine(content, ref position, contentType);
            lines.Add([.. line]);
        }

        return lines;
    }

    private static List<byte> ReadFirstLine(ReadOnlySpan<byte> content, ref int position, ContentType? contentType)
    {
        List<byte> line = [.. ReadUntil(content, ref position, LineFeed)];
        if (contentType == ContentType.Utf16LittleEndian)
        {
            ContinueUtf16Line(content, ref position, line, Zero, LineFeed);
        }
        else if (contentType == ContentType.Utf16BigEndian && !EndsUtf16Line(line, LineFeed, Zero))
        {
            ContinueUtf16Line(content, ref position, line, LineFeed, Zero);
        }

        return line;
    }

    private static List<byte> ReadLine(ReadOnlySpan<byte> content, ref int position, ContentType? contentType)
    {
        List<byte> line = [];
        switch (contentType)
        {
            case ContentType.Utf16LittleEndian:
                ContinueUtf16Line(content, ref position, line, Zero, LineFeed);
                break;
            case ContentType.Utf16BigEndian:
                ContinueUtf16Line(content, ref position, line, LineFeed, Zero);
                break;
            default:
                line.AddRange(ReadUntil(content, ref position, LineFeed));
                break;
        }

        return line;
    }

    private static void ContinueUtf16Line(ReadOnlySpan<byte> content, ref int position, List<byte> line, byte readUntil, byte precededBy)
    {
        while (position < content.Length)
        {
            line.AddRange(ReadUntil(content, ref position, readUntil));
            if (EndsUtf16Line(line, readUntil, precededBy))
            {
                return;
            }
        }
    }

    private static bool EndsUtf16Line(List<byte> line, byte last, byte beforeLast)
    {
        return line.Count >= 2 && line.Count % 2 == 0 && line[^2] == beforeLast && line[^1] == last;
    }

    private static byte[] ReadUntil(ReadOnlySpan<byte> content, ref int position, byte delimiter)
    {
        ReadOnlySpan<byte> rest = content[position..];
        int index = rest.IndexOf(delimiter);
        int length = index < 0 ? rest.Length : index + 1;
        position += length;
        return rest[..length].ToArray();
    }
}
