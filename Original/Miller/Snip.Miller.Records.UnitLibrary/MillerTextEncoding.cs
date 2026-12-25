using System.Buffers;
using System.Text;
using System.Text.Unicode;

namespace Snip.Miller.Records;

/// <summary>
/// UTF-8 without a byte order mark that loses no byte: mlr reads and writes bytes, and Snip's names and values are text. A byte that is no part
/// of a valid character is read as the lone surrogate 0xDC00 above it, U+DC80 for <c>80</c> to U+DCFF for <c>FF</c>, and that is written as the
/// byte again (ADR-0420). Any other lone surrogate, which no input gives, is written as U+FFFD.
/// </summary>
/// <remarks>Everything that turns bytes into Miller's text or back uses this one, or a byte is lost there.</remarks>
public sealed class MillerTextEncoding : Encoding
{
    /// <summary>What is added to a byte that is not part of valid UTF-8.</summary>
    private const int LoneByteOffset = 0xDC00;

    /// <summary>The most bytes one UTF-16 unit takes.</summary>
    private const int LargestUnitLength = 3;

    /// <summary>The most bytes a character that is cut short has.</summary>
    private const int LongestCutCharacter = 3;

    private MillerTextEncoding()
    {
    }

    /// <summary>Gets the encoding.</summary>
    public static MillerTextEncoding Instance { get; } = new();

    /// <summary>Tells whether a UTF-16 unit is one that holds a byte outside valid UTF-8. In text from this encoding it is never half of a pair.</summary>
    /// <param name="unit">The unit.</param>
    /// <returns>Whether it is U+DC80 to U+DCFF.</returns>
    public static bool IsLoneByte(char unit) => unit is >= '\udc80' and <= '\udcff';

    /// <summary>Gives the unit that holds a byte.</summary>
    /// <param name="value">The byte, from 80 on.</param>
    /// <returns>The lone surrogate.</returns>
    public static char HoldByte(byte value) => (char)(LoneByteOffset + value);

    /// <summary>Compares two texts by their bytes, as Go compares strings.</summary>
    /// <param name="first">The first text.</param>
    /// <param name="second">The second text.</param>
    /// <returns>Less than zero, zero or more than zero, as <paramref name="first"/> sorts before, with or after <paramref name="second"/>.</returns>
    public static int CompareBytes(string first, string second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        int same = first.AsSpan().CommonPrefixLength(second);
        if (same == first.Length || same == second.Length)
        {
            return first.Length.CompareTo(second.Length);
        }

        return char.IsSurrogate(first[same]) || char.IsSurrogate(second[same])
            ? CompareEncoded(first, second, same)
            : first[same].CompareTo(second[same]);
    }

    /// <summary>Splits text into what Go's <c>range</c> steps through: each character, and each byte that is part of none.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The pieces, of one UTF-16 unit or a surrogate pair.</returns>
    public static IEnumerable<string> Characters(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        for (int index = 0, length; index < text.Length; index += length)
        {
            length = char.IsSurrogatePair(text, index) ? 2 : 1;
            yield return text.Substring(index, length);
        }
    }

    /// <summary>Finds the first byte that is not UTF-8.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Its index, or -1 when there is none.</returns>
    public static int IndexOfLoneByte(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        int index = text.AsSpan().IndexOfAnyInRange('\udc80', '\udcff');
        while (index > 0 && char.IsHighSurrogate(text[index - 1]))
        {
            int next = text.AsSpan(index + 1).IndexOfAnyInRange('\udc80', '\udcff');
            index = next < 0 ? -1 : index + 1 + next;
        }

        return index;
    }

    /// <summary>Gives text that another program can hold: each byte that is not UTF-8 is U+FFFD.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text, which is <paramref name="text"/> itself when it holds no such byte.</returns>
    public static string WithoutLoneBytes(string text)
    {
        int first = IndexOfLoneByte(text);
        if (first < 0)
        {
            return text;
        }

        char[] units = text.ToCharArray();
        for (int index = first; index < units.Length; index++)
        {
            if (IsLoneByte(units[index]) && (index == first || !char.IsHighSurrogate(units[index - 1])))
            {
                units[index] = '\uFFFD';
            }
        }

        return new string(units);
    }

    /// <inheritdoc/>
    public override int GetMaxByteCount(int charCount) => checked((charCount + 1) * LargestUnitLength);

    /// <inheritdoc/>
    public override int GetMaxCharCount(int byteCount) => checked(byteCount + LongestCutCharacter);

    /// <inheritdoc/>
    public override int GetByteCount(char[] chars, int index, int count) => this.GetBytes(chars, index, count).Length;

    /// <inheritdoc/>
    public override int GetCharCount(byte[] bytes, int index, int count) => this.GetString(bytes, index, count).Length;

    /// <inheritdoc/>
    public override byte[] GetBytes(string s)
    {
        ArgumentNullException.ThrowIfNull(s);
        return ToBytes(s);
    }

    /// <inheritdoc/>
    public override byte[] GetBytes(char[] chars, int index, int count) => ToBytes(chars.AsSpan(index, count));

    /// <inheritdoc/>
    public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex) =>
        Encode(chars.AsSpan(charIndex, charCount), bytes.AsSpan(byteIndex), isEnd: true, out _);

    /// <inheritdoc/>
    public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex) =>
        Decode(bytes.AsSpan(byteIndex, byteCount), chars.AsSpan(charIndex), isEnd: true, out _);

    /// <inheritdoc/>
    public override string GetString(byte[] bytes, int index, int count)
    {
        char[] units = ArrayPool<char>.Shared.Rent(this.GetMaxCharCount(count));
        try
        {
            return new string(units, 0, this.GetChars(bytes, index, count, units, 0));
        }
        finally
        {
            ArrayPool<char>.Shared.Return(units);
        }
    }

    /// <inheritdoc/>
    public override Decoder GetDecoder() => new ByteKeepingDecoder();

    /// <inheritdoc/>
    public override Encoder GetEncoder() => new ByteRestoringEncoder();

    /// <summary>Compares the bytes of two texts from the character on in which they differ at <paramref name="same"/>.</summary>
    private static int CompareEncoded(string first, string second, int same)
    {
        int start = same > 0 && char.IsHighSurrogate(first[same - 1]) ? same - 1 : same;
        return Instance.GetBytes(first[start..]).AsSpan().SequenceCompareTo(Instance.GetBytes(second[start..]));
    }

    private static byte[] ToBytes(ReadOnlySpan<char> text)
    {
        byte[] bytes = ArrayPool<byte>.Shared.Rent(Instance.GetMaxByteCount(text.Length));
        try
        {
            return bytes[..Encode(text, bytes, isEnd: true, out _)];
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(bytes);
        }
    }

    /// <summary>Decodes bytes, all of them at the end of the input, else all but a character that is cut short.</summary>
    private static int Decode(ReadOnlySpan<byte> bytes, Span<char> units, bool isEnd, out int used)
    {
        used = 0;
        int count = 0;
        int read;
        int written;
        OperationStatus status;
        while ((status = Utf8.ToUtf16(bytes[used..], units[count..], out read, out written, replaceInvalidSequences: false, isEnd)) == OperationStatus.InvalidData)
        {
            used += read;
            count += written;
            units[count++] = HoldByte(bytes[used++]);
        }

        ThrowIfTooSmall(status);
        used += read;
        return count + written;
    }

    /// <summary>Encodes text, all of it at the end of the output, else all but the first half of a pair.</summary>
    private static int Encode(ReadOnlySpan<char> units, Span<byte> bytes, bool isEnd, out int used)
    {
        used = 0;
        int count = 0;
        int read;
        int written;
        OperationStatus status;
        while ((status = Utf8.FromUtf16(units[used..], bytes[count..], out read, out written, replaceInvalidSequences: false, isEnd)) == OperationStatus.InvalidData)
        {
            used += read;
            count += written;
            count += EncodeLoneSurrogate(units[used++], bytes[count..]);
        }

        ThrowIfTooSmall(status);
        used += read;
        return count + written;
    }

    private static int EncodeLoneSurrogate(char unit, Span<byte> bytes)
    {
        if (!IsLoneByte(unit))
        {
            return Rune.ReplacementChar.EncodeToUtf8(bytes);
        }

        bytes[0] = (byte)unit;
        return 1;
    }

    private static void ThrowIfTooSmall(OperationStatus status)
    {
        if (status == OperationStatus.DestinationTooSmall)
        {
            throw new ArgumentException("The output buffer is too small.");
        }
    }

    /// <summary>Decodes a stream, whose reads may cut a character anywhere.</summary>
    private sealed class ByteKeepingDecoder : Decoder
    {
        private readonly byte[] cut = new byte[LongestCutCharacter + 1];
        private int cutLength;

        public override void Reset() => this.cutLength = 0;

        public override int GetCharCount(byte[] bytes, int index, int count) => Instance.GetMaxCharCount(count);

        public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex) =>
            this.GetChars(bytes, byteIndex, byteCount, chars, charIndex, flush: false);

        public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex, bool flush) =>
            this.GetChars(bytes.AsSpan(byteIndex, byteCount), chars.AsSpan(charIndex), flush);

        public override int GetChars(ReadOnlySpan<byte> bytes, Span<char> chars, bool flush)
        {
            int count = 0;
            while (this.cutLength > 0 && !bytes.IsEmpty)
            {
                this.cut[this.cutLength++] = bytes[0];
                bytes = bytes[1..];
                count += this.DecodeCut(chars[count..], isEnd: false);
            }

            if (this.cutLength > 0)
            {
                return flush ? count + this.DecodeCut(chars[count..], isEnd: true) : count;
            }

            count += Decode(bytes, chars[count..], flush, out int used);
            bytes[used..].CopyTo(this.cut);
            this.cutLength = bytes.Length - used;
            return count;
        }

        private int DecodeCut(Span<char> chars, bool isEnd)
        {
            int count = Decode(this.cut.AsSpan(0, this.cutLength), chars, isEnd, out int used);
            this.cut.AsSpan(used, this.cutLength - used).CopyTo(this.cut);
            this.cutLength -= used;
            return count;
        }
    }

    /// <summary>Encodes a stream, whose writes may come between the halves of a pair.</summary>
    private sealed class ByteRestoringEncoder : Encoder
    {
        private char firstHalf;

        public override void Reset() => this.firstHalf = default;

        public override int GetByteCount(char[] chars, int index, int count, bool flush) => Instance.GetMaxByteCount(count);

        public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex, bool flush) =>
            this.GetBytes(chars.AsSpan(charIndex, charCount), bytes.AsSpan(byteIndex), flush);

        public override int GetBytes(ReadOnlySpan<char> chars, Span<byte> bytes, bool flush)
        {
            int count = 0;
            if (this.firstHalf != default && (flush || !chars.IsEmpty))
            {
                count = this.EncodeFirstHalf(ref chars, bytes);
            }

            count += Encode(chars, bytes[count..], flush, out int used);
            if (used < chars.Length)
            {
                this.firstHalf = chars[used];
            }

            return count;
        }

        /// <summary>Encodes the half the last write ended with, with its other half when the text starts with that.</summary>
        private int EncodeFirstHalf(ref ReadOnlySpan<char> chars, Span<byte> bytes)
        {
            char first = this.firstHalf;
            this.firstHalf = default;
            if (chars.IsEmpty || !char.IsLowSurrogate(chars[0]))
            {
                return Encode([first], bytes, isEnd: true, out _);
            }

            char second = chars[0];
            chars = chars[1..];
            return Encode([first, second], bytes, isEnd: true, out _);
        }
    }
}
