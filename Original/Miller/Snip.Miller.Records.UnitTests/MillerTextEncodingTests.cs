using System.Text;

namespace Snip.Miller.Records;

[TestClass]
public sealed class MillerTextEncodingTests
{
    // An attribute cannot hold a lone surrogate, so those are given as bytes, or in the test itself.

    /// <summary>Valid characters of every length, a byte order mark, lone bytes, characters cut short, an overlong form and an encoded surrogate.</summary>
    private static readonly byte[] Mixed =
    [
        0xEF, 0xBB, 0xBF, (byte)'a', 0xE9, (byte)'\n', 0xC3, 0xA9, 0xE2, 0x82, (byte)'b', 0xE2, 0x82, 0xAC, 0xF0, 0x9F, 0x98, 0xF0, 0x9F, 0x98, 0x80,
        0x80, 0xBF, 0xC0, 0x80, 0xED, 0xA0, 0x80, 0xF5, 0xFF, 0, 0xF0, 0x9F,
    ];

    private static readonly MillerTextEncoding Encoding = MillerTextEncoding.Instance;

    [TestMethod]
    [DataRow(new byte[] { 0xFF }, new[] { 0xDCFF })]
    [DataRow(new byte[] { 0x80, (byte)'a' }, new[] { 0xDC80, 'a' })]
    [DataRow(new byte[] { 0xE2, 0x82 }, new[] { 0xDCE2, 0xDC82 }, DisplayName = "a character cut short is one unit for each byte")]
    [DataRow(new byte[] { 0xED, 0xB2, 0x80 }, new[] { 0xDCED, 0xDCB2, 0xDC80 }, DisplayName = "an encoded surrogate is not UTF-8")]
    [DataRow(new byte[] { 0xC3, 0xA9, 0xEF, 0xBF, 0xBD }, new[] { 0xE9, 0xFFFD }, DisplayName = "a real U+FFFD stays")]
    public void GetString_BytesOutsideUtf8_AreLoneSurrogatesThatGiveTheBytesBack(byte[] bytes, int[] expected)
    {
        string text = Encoding.GetString(bytes);

        Assert.AreSequenceEqual(expected, text.Select(unit => (int)unit));
        Assert.AreSequenceEqual(bytes, Encoding.GetBytes(text));
        Assert.AreEqual(bytes.Length, Encoding.GetByteCount(text));
        Assert.AreEqual(text.Length, Encoding.GetCharCount(bytes));
        Assert.AreSequenceEqual(bytes, Encoding.GetBytes(text.ToCharArray()));
    }

    [TestMethod]
    public void StreamReaderAndWriter_AnyReadSize_GiveEveryByteBack()
    {
        for (int readSize = 1; readSize <= Mixed.Length; readSize++)
        {
            using StreamReader reader = new(new SmallReadsStream(Mixed, readSize), Encoding, detectEncodingFromByteOrderMarks: false);
            string text = reader.ReadToEnd();

            Assert.AreEqual(Encoding.GetString(Mixed), text, $"reads of {readSize}");
        }

        using MemoryStream written = new();
        using (StreamWriter writer = new(written, Encoding) { AutoFlush = true })
        {
            foreach (char unit in Encoding.GetString(Mixed))
            {
                writer.Write(unit);
            }
        }

        Assert.AreSequenceEqual(Mixed, written.ToArray());
    }

    /// <summary>The reader's buffer ends inside a character, and inside one that is cut short.</summary>
    [TestMethod]
    [DataRow(4096)]
    [DataRow(1024)]
    public void StreamReaderAndWriter_CharacterAcrossTheBufferEnd_IsKept(int bufferSize)
    {
        for (int before = bufferSize - 5; before <= bufferSize + 1; before++)
        {
            byte[] bytes = [.. Enumerable.Repeat((byte)'x', before), .. Mixed];
            using StreamReader reader = new(new MemoryStream(bytes), Encoding, detectEncodingFromByteOrderMarks: false, bufferSize);
            using MemoryStream written = new();
            using (StreamWriter writer = new(written, Encoding, bufferSize))
            {
                writer.Write(reader.ReadToEnd());
            }

            Assert.AreSequenceEqual(bytes, written.ToArray());
        }
    }

    [TestMethod]
    public void Decoder_InputThatEndsInsideACharacter_GivesItsBytesOnlyAtTheEnd()
    {
        Decoder decoder = Encoding.GetDecoder();
        char[] units = new char[decoder.GetCharCount([0xF0, 0x9F, 0x98], 0, 3)];

        Assert.AreEqual(0, decoder.GetChars([0xF0, 0x9F], 0, 2, units, 0));
        Assert.AreEqual(0, decoder.GetChars([0x98], 0, 1, units, 0));
        Assert.AreEqual(3, decoder.GetChars([], 0, 0, units, 0, flush: true));
        Assert.AreEqual("\udcf0\udc9f\udc98", new string(units, 0, 3));

        decoder.GetChars([0xF0, 0x9F], 0, 2, units, 0);
        decoder.Reset();
        Assert.AreEqual(0, decoder.GetChars([], 0, 0, units, 0, flush: true));
    }

    [TestMethod]
    public void Encoder_PairAcrossTwoWrites_IsOneCharacterAndAHalfAloneIsReplaced()
    {
        Encoder encoder = Encoding.GetEncoder();
        byte[] bytes = new byte[encoder.GetByteCount(['a', 'b'], 0, 2, flush: true)];

        Assert.AreEqual(0, encoder.GetBytes(['\ud83d'], 0, 1, bytes, 0, flush: false));
        Assert.AreEqual(4, encoder.GetBytes(['\ude00'], 0, 1, bytes, 0, flush: false));
        Assert.AreSequenceEqual(new byte[] { 0xF0, 0x9F, 0x98, 0x80 }, bytes[..4]);

        encoder.GetBytes(['\ud83d'], 0, 1, bytes, 0, flush: false);
        Assert.AreEqual(4, encoder.GetBytes(['x'], 0, 1, bytes, 0, flush: false));
        Assert.AreSequenceEqual(new byte[] { 0xEF, 0xBF, 0xBD, (byte)'x' }, bytes[..4]);

        encoder.GetBytes(['\ud83d'], 0, 1, bytes, 0, flush: false);
        Assert.AreEqual(3, encoder.GetBytes([], 0, 0, bytes, 0, flush: true));

        encoder.GetBytes(['\ud83d'], 0, 1, bytes, 0, flush: false);
        encoder.Reset();
        Assert.AreEqual(0, encoder.GetBytes([], 0, 0, bytes, 0, flush: true));
    }

    [TestMethod]
    [DataRow(0xD83D)]
    [DataRow(0xDC00)]
    [DataRow(0xDC7F)]
    [DataRow(0xDD00)]
    public void GetBytes_SurrogateThatHoldsNoByte_IsTheReplacementCharacter(int unit) =>
        Assert.AreSequenceEqual(new byte[] { 0xEF, 0xBF, 0xBD }, Encoding.GetBytes(((char)unit).ToString()));

    [TestMethod]
    public void GetBytesAndGetChars_BufferTooSmall_Throw()
    {
        Assert.ThrowsExactly<ArgumentException>(() => Encoding.GetBytes(['\u00e9'], 0, 1, new byte[1], 0));
        Assert.ThrowsExactly<ArgumentException>(() => Encoding.GetChars([(byte)'a', (byte)'b'], 0, 2, new char[1], 0));
    }

    [TestMethod]
    [DataRow("a", "b", -1)]
    [DataRow("a", "a", 0)]
    [DataRow("a", "ab", -1)]
    [DataRow("ab", "a", 1)]
    [DataRow("B", "a", -1)]
    [DataRow("\uFFFD", "\U0001F600", -1)]
    [DataRow("\U0001F600x", "\U0001F600y", -1)]
    [DataRow("\U0001F600", "\U0001F601", -1)]
    public void CompareBytes_TwoTexts_OrdersByTheirBytes(string first, string second, int expected)
    {
        Assert.AreEqual(expected, Math.Sign(MillerTextEncoding.CompareBytes(first, second)));
        Assert.AreEqual(-expected, Math.Sign(MillerTextEncoding.CompareBytes(second, first)));
    }

    [TestMethod]
    public void CompareBytes_LoneBytes_AreOrderedAsBytes()
    {
        string[] inOrder = ["z", "\udc80", "\u00e9", "\uFF01", "\ud83d\ude00", "\udcfe", "\udcff"];

        foreach ((string first, string second) in inOrder.Zip(inOrder.Skip(1)))
        {
            Assert.IsLessThan(0, MillerTextEncoding.CompareBytes(first, second));
            Assert.IsGreaterThan(0, MillerTextEncoding.CompareBytes("x" + second, "x" + first));
        }

        Assert.IsLessThan(0, MillerTextEncoding.CompareBytes("\ud83d\udc80", "\ud83d\udc81"));
    }

    /// <summary>The second half of a pair can be U+DC80 to U+DCFF too, and is no byte.</summary>
    [TestMethod]
    public void WithoutLoneBytes_Text_HasTheReplacementCharacterForEachByte()
    {
        const string wellFormed = "a\u00e9\ud83d\udc80";

        Assert.AreSame(wellFormed, MillerTextEncoding.WithoutLoneBytes(wellFormed));
        Assert.AreEqual("\uFFFDa\uFFFD", MillerTextEncoding.WithoutLoneBytes("\udcffa\udc80"));
        Assert.AreEqual("\ud83d\udc80\uFFFD\ud83d\udc80", MillerTextEncoding.WithoutLoneBytes("\ud83d\udc80\udc80\ud83d\udc80"));
        Assert.AreEqual(0, MillerTextEncoding.IndexOfLoneByte("\udc80"));
        Assert.AreEqual(2, MillerTextEncoding.IndexOfLoneByte("\ud83d\udc80\udc80"));
    }

    [TestMethod]
    public void Characters_Text_KeepsPairsAndLoneBytes() =>
        Assert.AreSequenceEqual(["a", "\ud83d\udc80", "\udc80", "\udcff"], MillerTextEncoding.Characters("a\ud83d\udc80\udc80\udcff"));

    /// <summary>Gives a few bytes at a time, as a pipe may.</summary>
    private sealed class SmallReadsStream(byte[] bytes, int readSize) : MemoryStream(bytes)
    {
        public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, Math.Min(count, readSize));

        public override int Read(Span<byte> buffer) => base.Read(buffer[..Math.Min(buffer.Length, readSize)]);
    }
}
