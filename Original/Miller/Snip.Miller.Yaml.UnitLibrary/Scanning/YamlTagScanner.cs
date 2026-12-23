// Ported to C# from scannerc.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
using System.Buffers;

namespace Snip.Miller.Yaml.Scanning;

/// <summary>Reads tags, anchors and aliases.</summary>
internal static class YamlTagScanner
{
    private static readonly SearchValues<byte> UriPunctuation = SearchValues.Create(";/?:@&=+$,.!~*'()[]%"u8);

    /// <summary>Reads the anchor or alias whose <c>&amp;</c> or <c>*</c> is here.</summary>
    public static YamlToken ScanAnchor(YamlCharacterInput input, YamlTokenKind kind)
    {
        YamlMark start = input.Mark;
        input.Skip();
        YamlTextBuilder name = new();
        ReadWord(input, name);
        if (name.Length == 0 || !(input.IsBlankBreakOrEnd(0) || "?:,]}%@`"u8.Contains(input[0])))
        {
            throw YamlException.FromScanner(start, input.Mark, "did not find expected alphabetic or numeric character");
        }

        return new YamlToken(kind, start) { Value = name.ToString() };
    }

    /// <summary>Reads the tag whose <c>!</c> is here.</summary>
    public static YamlToken ScanTag(YamlCharacterInput input)
    {
        YamlMark start = input.Mark;
        input.Require(2);
        (string handle, string suffix) = input[1] == '<' ? (string.Empty, ReadWholeTag(input, start)) : ReadHandleAndSuffix(input, start);
        input.Require(1);
        return input.IsBlankBreakOrEnd(0)
            ? new YamlToken(YamlTokenKind.Tag, start) { Value = handle, Suffix = suffix }
            : throw YamlException.FromScanner(start, input.Mark, "did not find expected whitespace or line break");
    }

    /// <summary>Reads a tag handle: <c>!</c>, <c>!!</c> or <c>!name!</c>, or <c>!name</c> when it is not a handle after all.</summary>
    public static string ReadHandle(YamlCharacterInput input, YamlMark start)
    {
        input.Require(1);
        if (input[0] != '!')
        {
            throw YamlException.FromScanner(start, input.Mark, "did not find expected '!'");
        }

        YamlTextBuilder handle = new();
        input.ReadInto(handle);
        ReadWord(input, handle);
        if (input[0] == '!')
        {
            input.ReadInto(handle);
        }

        return handle.ToString();
    }

    /// <summary>Reads the rest of a tag, or the prefix a <c>%TAG</c> line gives.</summary>
    /// <param name="input">The text.</param>
    /// <param name="mayBeEmpty">Whether part of the tag was read already.</param>
    /// <param name="start">Where the tag or directive starts.</param>
    /// <returns>The text, with <c>%</c> escapes decoded.</returns>
    public static string ReadUri(YamlCharacterInput input, bool mayBeEmpty, YamlMark start)
    {
        YamlTextBuilder uri = new();
        input.Require(1);
        while (input.IsWord(0) || UriPunctuation.Contains(input[0]))
        {
            if (input[0] == '%')
            {
                ReadEscapedCharacter(input, uri, start);
            }
            else
            {
                input.ReadInto(uri);
            }

            input.Require(1);
        }

        return uri.Length > 0 || mayBeEmpty
            ? uri.ToString()
            : throw YamlException.FromScanner(start, input.Mark, "did not find expected tag URI");
    }

    /// <summary>Reads letters, digits, <c>_</c> and <c>-</c>.</summary>
    public static void ReadWord(YamlCharacterInput input, YamlTextBuilder word)
    {
        input.Require(1);
        while (input.IsWord(0))
        {
            input.ReadInto(word);
            input.Require(1);
        }
    }

    private static string ReadWholeTag(YamlCharacterInput input, YamlMark start)
    {
        input.Skip(2);
        string tag = ReadUri(input, mayBeEmpty: false, start);
        if (input[0] != '>')
        {
            throw YamlException.FromScanner(start, input.Mark, "did not find the expected '>'");
        }

        input.Skip();
        return tag;
    }

    private static (string Handle, string Suffix) ReadHandleAndSuffix(YamlCharacterInput input, YamlMark start)
    {
        string handle = ReadHandle(input, start);
        if (handle.Length > 1 && handle.EndsWith('!'))
        {
            return (handle, ReadUri(input, mayBeEmpty: false, start));
        }

        string suffix = string.Concat(handle.AsSpan(1), ReadUri(input, mayBeEmpty: true, start));
        return suffix.Length == 0 ? (string.Empty, "!") : ("!", suffix);
    }

    /// <summary>Reads one character written as the <c>%</c> escapes of its UTF-8 bytes.</summary>
    private static void ReadEscapedCharacter(YamlCharacterInput input, YamlTextBuilder uri, YamlMark start)
    {
        byte leading = ReadEscapedByte(input, start);
        uri.Append(leading);
        int trailing = TrailingBytesAfter(leading);
        if (trailing < 0)
        {
            throw YamlException.FromScanner(start, input.Mark, "found an incorrect leading UTF-8 octet");
        }

        for (; trailing > 0; trailing--)
        {
            byte next = ReadEscapedByte(input, start);
            if ((next & 0xC0) != 0x80)
            {
                throw YamlException.FromScanner(start, input.Mark, "found an incorrect trailing UTF-8 octet");
            }

            uri.Append(next);
        }
    }

    // Negative for a byte that cannot start a character.
    private static int TrailingBytesAfter(byte leading) => leading switch
    {
        < 0x80 => 0,
        < 0xC0 => -1,
        < 0xE0 => 1,
        < 0xF0 => 2,
        < 0xF8 => 3,
        _ => -1,
    };

    private static byte ReadEscapedByte(YamlCharacterInput input, YamlMark start)
    {
        input.Require(3);
        if (input[0] != '%' || !char.IsAsciiHexDigit((char)input[1]) || !char.IsAsciiHexDigit((char)input[2]))
        {
            throw YamlException.FromScanner(start, input.Mark, "did not find URI escaped octet");
        }

        byte value = Convert.FromHexString([(char)input[1], (char)input[2]])[0];
        input.Skip(3);
        return value;
    }
}
