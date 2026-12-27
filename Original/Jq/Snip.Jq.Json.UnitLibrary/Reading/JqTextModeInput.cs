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

    /// <summary>
    /// Translates an input that arrives in blocks as <see cref="Translate"/> does the whole of it: a CR that ends a block
    /// waits for the next one, and no block is asked for after the one with the Ctrl-Z.
    /// </summary>
    /// <param name="blocks">The input, in blocks of any length.</param>
    /// <returns>The blocks jq sees, none of them empty.</returns>
    public static IEnumerable<ReadOnlyMemory<byte>> TranslateBlocks(IEnumerable<ReadOnlyMemory<byte>> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        return Translated(blocks);
    }

    private static IEnumerable<ReadOnlyMemory<byte>> Translated(IEnumerable<ReadOnlyMemory<byte>> blocks)
    {
        bool carriageReturnHeld = false;
        foreach (ReadOnlyMemory<byte> block in blocks)
        {
            int end = block.Span.IndexOf(EndOfFile);
            byte[] translated = TranslateNext(block.Span[..(end < 0 ? block.Length : end)], ref carriageReturnHeld);
            if (translated.Length > 0)
            {
                yield return translated;
            }

            if (end >= 0)
            {
                break;
            }
        }

        if (carriageReturnHeld)
        {
            yield return new[] { (byte)'\r' };
        }
    }

    /// <summary>Translates the next part of an input, after the CR held back from the part before it, and holds back one that ends it.</summary>
    private static byte[] TranslateNext(ReadOnlySpan<byte> part, ref bool carriageReturnHeld)
    {
        byte[] joined = [.. carriageReturnHeld ? "\r"u8 : default, .. part];
        carriageReturnHeld = joined is [.., (byte)'\r'];
        return Translate(joined.AsSpan(0, joined.Length - (carriageReturnHeld ? 1 : 0)));
    }
}
