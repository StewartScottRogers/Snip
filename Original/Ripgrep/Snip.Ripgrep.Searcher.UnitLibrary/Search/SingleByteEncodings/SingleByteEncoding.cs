using System.Text;

namespace Snip.Ripgrep.Searcher.Search.SingleByteEncodings;

/// <summary>A single-byte encoding built from a WHATWG index: bytes 0x00-0x7F are ASCII and bytes 0x80-0xFF are the 128 code points the index gives. A character the index lacks encodes as <c>?</c>.</summary>
internal sealed class SingleByteEncoding : Encoding
{
    private const int AsciiEnd = 0x80;
    private readonly string name;
    private readonly string highHalf;
    private readonly Dictionary<char, byte> bytesByChar = [];

    /// <summary>Builds the encoding from its WHATWG name and the code points of bytes 0x80-0xFF.</summary>
    /// <param name="name">The WHATWG name, reported as <see cref="WebName"/>.</param>
    /// <param name="highHalf">128 characters: the code points of bytes 0x80 to 0xFF, in order.</param>
    internal SingleByteEncoding(string name, string highHalf)
    {
        this.name = name;
        this.highHalf = highHalf;
        for (int index = 0; index < highHalf.Length; index++)
        {
            bytesByChar[highHalf[index]] = (byte)(AsciiEnd + index);
        }
    }

    /// <inheritdoc/>
    public override string WebName => name;

    /// <inheritdoc/>
    public override int GetByteCount(char[] chars, int index, int count) => count;

    /// <inheritdoc/>
    public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex)
    {
        for (int offset = 0; offset < charCount; offset++)
        {
            bytes[byteIndex + offset] = ByteOf(chars[charIndex + offset]);
        }

        return charCount;
    }

    /// <inheritdoc/>
    public override int GetCharCount(byte[] bytes, int index, int count) => count;

    /// <inheritdoc/>
    public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex)
    {
        for (int offset = 0; offset < byteCount; offset++)
        {
            byte value = bytes[byteIndex + offset];
            chars[charIndex + offset] = value < AsciiEnd ? (char)value : highHalf[value - AsciiEnd];
        }

        return byteCount;
    }

    /// <inheritdoc/>
    public override int GetMaxByteCount(int charCount) => charCount;

    /// <inheritdoc/>
    public override int GetMaxCharCount(int byteCount) => byteCount;

    private byte ByteOf(char character)
    {
        if (character < AsciiEnd)
        {
            return (byte)character;
        }

        return bytesByChar.TryGetValue(character, out byte found) ? found : (byte)'?';
    }
}
