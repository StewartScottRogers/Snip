namespace Snip.Jq.Json.Writing;

/// <summary>
/// What the Windows build of jq-1.8.2 writes to standard output in text mode, as measured: each LF
/// becomes CR LF, including an LF inside a raw string, and a CR stays as it is. jq writes in text mode
/// unless <c>-b</c> is given; on Linux and macOS it writes the bytes as they are.
/// </summary>
public static class JqTextModeOutput
{
    /// <summary>Gives the bytes jq's Windows build writes for <paramref name="bytes"/> in text mode.</summary>
    /// <param name="bytes">The bytes jq writes.</param>
    /// <returns>The bytes that reach standard output.</returns>
    public static byte[] Translate(ReadOnlySpan<byte> bytes)
    {
        List<byte> translated = new(bytes.Length);
        foreach (byte value in bytes)
        {
            if (value == (byte)'\n')
            {
                translated.Add((byte)'\r');
            }

            translated.Add(value);
        }

        return [.. translated];
    }
}
