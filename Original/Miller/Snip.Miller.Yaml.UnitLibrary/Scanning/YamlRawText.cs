// Ported to C# from readerc.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
using System.Buffers.Binary;

namespace Snip.Miller.Yaml.Scanning;

/// <summary>
/// The input's bytes, read 512 at a time as the library reads them, and decoded one character at a time. The size
/// matters: a character that is not allowed is reported as soon as its 512 bytes are decoded, before a syntax error
/// that comes earlier in them.
/// </summary>
internal sealed class YamlRawText(Stream input)
{
    /// <summary>What <see cref="Decode"/> gives when the character goes on in bytes not read yet.</summary>
    public const int NeedsMoreBytes = -1;

    private const int ChunkSize = 512;

    private readonly byte[] chunk = new byte[ChunkSize];
    private int position;
    private int length;
    private Func<int>? decode;

    /// <summary>Gets a value indicating whether the input has no more bytes to read.</summary>
    public bool HasEnded { get; private set; }

    /// <summary>Gets a value indicating whether every byte read has been decoded.</summary>
    public bool IsExhausted => this.position == this.length;

    private ReadOnlySpan<byte> Unread => this.chunk.AsSpan(this.position, this.length - this.position);

    /// <summary>Reads more bytes after the ones not decoded yet.</summary>
    public void Refill()
    {
        this.Unread.CopyTo(this.chunk);
        this.length -= this.position;
        this.position = 0;
        int read = input.Read(this.chunk, this.length, ChunkSize - this.length);
        this.length += read;
        this.HasEnded = read == 0;
    }

    /// <summary>Decodes the next character, or gives <see cref="NeedsMoreBytes"/>.</summary>
    public int Decode()
    {
        int character = this.decode!();
        return character == NeedsMoreBytes || IsAllowed(character)
            ? character
            : throw YamlException.WithoutLine("control characters are not allowed");
    }

    /// <summary>Finds the encoding from the byte order mark, once, and steps over the mark.</summary>
    public void DetermineEncoding()
    {
        if (this.decode is not null)
        {
            return;
        }

        while (!this.HasEnded && this.length < 3)
        {
            this.Refill();
        }

        this.ChooseDecoder();
    }

    private void ChooseDecoder()
    {
        this.decode = this.DecodeUtf8;
        if (this.Unread.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xFE]))
        {
            this.decode = () => this.DecodeUtf16(BinaryPrimitives.ReadUInt16LittleEndian);
            this.position = 2;
        }
        else if (this.Unread.StartsWith((ReadOnlySpan<byte>)[0xFE, 0xFF]))
        {
            this.decode = () => this.DecodeUtf16(BinaryPrimitives.ReadUInt16BigEndian);
            this.position = 2;
        }
        else if (this.Unread.StartsWith("\uFEFF"u8))
        {
            this.position = 3;
        }
    }

    private static bool IsAllowed(int character) => character switch
    {
        < 0x20 => character is '\t' or '\n' or '\r',
        < 0xA0 => character is < 0x7F or 0x85,
        _ => character is not (0xFFFE or 0xFFFF),
    };

    private static int WidthOf(byte leading) => leading switch
    {
        < 0x80 => 1,
        < 0xC0 => throw YamlException.WithoutLine("invalid leading UTF-8 octet"),
        < 0xE0 => 2,
        < 0xF0 => 3,
        < 0xF8 => 4,
        _ => throw YamlException.WithoutLine("invalid leading UTF-8 octet"),
    };

    private static int SmallestOfWidth(int width) => width switch
    {
        2 => 0x80,
        3 => 0x800,
        _ => 0x10000,
    };

    private int DecodeUtf8()
    {
        byte leading = this.chunk[this.position];
        int width = WidthOf(leading);
        if (width == 1)
        {
            this.position++;
            return leading;
        }

        if (this.Lacks(width, "incomplete UTF-8 octet sequence"))
        {
            return NeedsMoreBytes;
        }

        int character = leading & (0x7F >> width);
        foreach (byte trailing in this.Unread[1..width])
        {
            character = (trailing & 0xC0) == 0x80
                ? (character << 6) + (trailing & 0x3F)
                : throw YamlException.WithoutLine("invalid trailing UTF-8 octet");
        }

        this.position += width;
        return CheckedCharacter(character, width);
    }

    private static int CheckedCharacter(int character, int width)
    {
        if (character < SmallestOfWidth(width))
        {
            throw YamlException.WithoutLine("invalid length of a UTF-8 sequence");
        }

        return character is (>= 0xD800 and <= 0xDFFF) or > 0x10FFFF
            ? throw YamlException.WithoutLine("invalid Unicode character")
            : character;
    }

    private int DecodeUtf16(ReadCodeUnit read)
    {
        if (this.Lacks(2, "incomplete UTF-16 character"))
        {
            return NeedsMoreBytes;
        }

        char first = (char)read(this.Unread);
        if (char.IsLowSurrogate(first))
        {
            throw YamlException.WithoutLine("unexpected low surrogate area");
        }

        if (!char.IsHighSurrogate(first))
        {
            this.position += 2;
            return first;
        }

        if (this.Lacks(4, "incomplete UTF-16 surrogate pair"))
        {
            return NeedsMoreBytes;
        }

        char second = (char)read(this.Unread[2..]);
        this.position += 4;
        return char.IsLowSurrogate(second)
            ? char.ConvertToUtf32(first, second)
            : throw YamlException.WithoutLine("expected low surrogate area");
    }

    private bool Lacks(int width, string problemAtEnd)
    {
        bool lacks = this.Unread.Length < width;
        return lacks && this.HasEnded ? throw YamlException.WithoutLine(problemAtEnd) : lacks;
    }

    private delegate ushort ReadCodeUnit(ReadOnlySpan<byte> bytes);
}
