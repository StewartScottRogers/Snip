using System.Text;

namespace Snip.Jq.Json.Values;

/// <summary>
/// Turns UTF-8 bytes into text as jq-1.8.2's <c>jvp_utf8_next</c> does: each bad sequence becomes
/// one U+FFFD, an overlong form, a surrogate and a code point past U+10FFFF included, and a sequence
/// cut short by the end of the bytes swallows the rest of them.
/// </summary>
public static class JqUtf8
{
    private const char ReplacementCharacter = '\uFFFD';
    private const int ContinuationMask = 0xC0;
    private const int ContinuationBits = 0x80;

    /// <summary>Decodes <paramref name="bytes"/> into text the way jq does.</summary>
    /// <param name="bytes">The UTF-8 bytes, possibly malformed.</param>
    /// <returns>The text, with U+FFFD for each bad sequence.</returns>
    public static string Decode(ReadOnlySpan<byte> bytes)
    {
        StringBuilder text = new(bytes.Length);
        int index = 0;
        while (index < bytes.Length)
        {
            index += AppendNext(bytes[index..], text);
        }

        return text.ToString();
    }

    internal static void Encode(int codePoint, List<byte> bytes)
    {
        if (codePoint < 0x80)
        {
            bytes.Add((byte)codePoint);
            return;
        }

        int length = codePoint < 0x800 ? 2 : codePoint < 0x10000 ? 3 : 4;
        bytes.Add((byte)((0xF00 >> length) | (codePoint >> (6 * (length - 1)))));
        for (int shift = 6 * (length - 2); shift >= 0; shift -= 6)
        {
            bytes.Add((byte)(ContinuationBits | ((codePoint >> shift) & 0x3F)));
        }
    }

    private static int AppendNext(ReadOnlySpan<byte> bytes, StringBuilder text)
    {
        byte first = bytes[0];
        int length = SequenceLength(first);
        if (length <= 1)
        {
            text.Append(length == 1 ? (char)first : ReplacementCharacter);
            return 1;
        }

        if (length > bytes.Length)
        {
            text.Append(ReplacementCharacter);
            return bytes.Length;
        }

        return AppendSequence(bytes[..length], text);
    }

    private static int AppendSequence(ReadOnlySpan<byte> sequence, StringBuilder text)
    {
        int codePoint = sequence[0] & (0x7F >> sequence.Length);
        for (int index = 1; index < sequence.Length; index++)
        {
            if ((sequence[index] & ContinuationMask) != ContinuationBits)
            {
                text.Append(ReplacementCharacter);
                return index;
            }

            codePoint = (codePoint << 6) | (sequence[index] & 0x3F);
        }

        bool valid = codePoint >= FirstCodePoint(sequence.Length) && Rune.IsValid(codePoint);
        text.Append(valid ? new Rune(codePoint).ToString() : ReplacementCharacter.ToString());
        return sequence.Length;
    }

    private static int SequenceLength(byte first)
    {
        return first switch
        {
            < 0x80 => 1,
            >= 0xC2 and <= 0xDF => 2,
            >= 0xE0 and <= 0xEF => 3,
            >= 0xF0 and <= 0xF4 => 4,
            _ => 0,
        };
    }

    private static int FirstCodePoint(int length)
    {
        return length switch
        {
            2 => 0x80,
            3 => 0x800,
            _ => 0x10000,
        };
    }
}
