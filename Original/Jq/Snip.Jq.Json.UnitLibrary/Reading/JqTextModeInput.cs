namespace Snip.Jq.Json.Reading;

/// <summary>
/// What the Windows build of jq-1.8.2 reads from a file opened in text mode, as measured: each CR LF
/// becomes LF, a lone CR stays, and Ctrl-Z (0x1A) ends the input. jq opens input files in text mode,
/// and standard input unless <c>-b</c> is given; on Linux and macOS jq reads the bytes as they are.
/// </summary>
public static class JqTextModeInput
{
    private const byte EndOfFile = 0x1A;

    /// <summary>Gives the bytes jq's Windows build reads from <paramref name="bytes"/> in text mode.</summary>
    /// <param name="bytes">The bytes of the input.</param>
    /// <returns>The bytes jq sees.</returns>
    public static byte[] Translate(ReadOnlySpan<byte> bytes)
    {
        int end = bytes.IndexOf(EndOfFile);
        ReadOnlySpan<byte> text = end < 0 ? bytes : bytes[..end];
        List<byte> translated = new(text.Length);
        for (int index = 0; index < text.Length; index++)
        {
            bool carriageReturnBeforeLineFeed = text[index] == (byte)'\r' && index + 1 < text.Length && text[index + 1] == (byte)'\n';
            if (!carriageReturnBeforeLineFeed)
            {
                translated.Add(text[index]);
            }
        }

        return [.. translated];
    }
}
