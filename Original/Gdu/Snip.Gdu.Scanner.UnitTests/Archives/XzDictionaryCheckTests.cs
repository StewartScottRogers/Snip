namespace Snip.Gdu.Scanner.Archives;

/// <summary>What is said of a broken structure is gdu 6.0.0's <c>internal/xzcheck</c>; no stream footer and a large dictionary were measured.</summary>
[TestClass]
public sealed class XzDictionaryCheckTests
{
    private const int IndexStart = 32;
    private const int BlockHeader = 12;

    // The lines one and two, written by xz 5.8.
    private static byte[] Whole => Convert.FromBase64String("/Td6WFoAAAFpIt42A8AMCCEBDAAAAAAAftNv6AEAB29uZQp0d28KAOYLuhIAASAIuxnZu5BCmQ0BAAAAAAFZWg==");

    [TestMethod]
    public void ThrowUnlessReadable_StreamsWithPadding_AreReadable()
    {
        Assert.AreEqual(string.Empty, ReasonAgainst(Whole));
        Assert.AreEqual(string.Empty, ReasonAgainst([.. Whole, 0, 0, 0, 0, .. Whole, 0, 0, 0, 0]));
        Assert.AreEqual(string.Empty, ReasonAgainst([]));
    }

    [TestMethod]
    public void ThrowUnlessReadable_CutOff_SaysWhatIsMissing()
    {
        Assert.AreEqual("xz: no stream footer", ReasonAgainst(Whole[..^4]));
        Assert.AreEqual("xz: truncated stream", ReasonAgainst(Whole[..12]));

        // A stream found from the end that leaves two bytes before it.
        Assert.AreEqual("xz: truncated file", ReasonAgainst([.. Whole[..6], .. Whole[4..]]));
    }

    [TestMethod]
    [DataRow((byte)28, "")]
    [DataRow((byte)29, "xz: the dictionary asked for is too large: 96 MiB")]
    [DataRow((byte)40, "xz: the dictionary asked for is too large: 4095 MiB")]
    [DataRow((byte)41, "lzma: invalid dictionary size code")]
    public void ThrowUnlessReadable_DictionaryCodes_AreChecked(byte code, string reason) => Assert.AreEqual(reason, ReasonAgainstChanged(BlockHeader + 6, code));

    [TestMethod]
    public void ThrowUnlessReadable_BrokenIndex_SaysWhatIsWrong()
    {
        int index = Array.LastIndexOf(Whole, (byte)0x20) - 2;

        Assert.AreEqual("xz: no index", ReasonAgainstChanged(index, 1));
        Assert.AreEqual("xz: invalid index", ReasonAgainstChanged(index + 1, 100));
        Assert.AreEqual("xz: invalid index record", ReasonAgainstChanged(index + 1, 3));
        Assert.AreEqual("xz: blocks out of the file", ReasonAgainstChanged(index + 2, 0x7F));
        Assert.AreEqual("xz: index out of the file", ReasonAgainstChanged(Whole.Length - 8, 0x7F));
    }

    [TestMethod]
    public void ThrowUnlessReadable_IndexNumbersTooLong_AreInvalid()
    {
        Assert.AreEqual("xz: invalid index", ReasonAgainst(WithIndex([0, .. Enumerable.Repeat((byte)0xFF, 11)])));
        Assert.AreEqual("xz: invalid index", ReasonAgainst(WithIndex([0, .. Enumerable.Repeat((byte)0xFF, 9), 2, 0])));
        Assert.AreEqual("xz: invalid index record", ReasonAgainst(WithIndex([0, 1, .. Enumerable.Repeat((byte)0xFF, 9), 1])));
        Assert.AreEqual("xz: invalid index record", ReasonAgainst(WithIndex([0, 1, 4, 0xFF])));
    }

    [TestMethod]
    [DataRow(0, 0, "xz: no block header")]
    [DataRow(2, 0xFF, "xz: invalid block header")]
    [DataRow(4, 0xFF, "xz: invalid filter")]
    [DataRow(5, 0x7F, "xz: invalid filter")]
    [DataRow(5, 2, "xz: invalid LZMA2 filter")]
    public void ThrowUnlessReadable_BrokenBlockHeader_SaysWhatIsWrong(int offset, int value, string reason)
    {
        byte[] damaged = Whole;
        damaged[BlockHeader + offset] = (byte)value;
        if (value == 0xFF)
        {
            damaged.AsSpan(BlockHeader + offset, 16 - offset).Fill(0xFF);
        }

        Assert.AreEqual(reason, ReasonAgainst(damaged));
    }

    private static string ReasonAgainstChanged(int index, byte value)
    {
        byte[] changed = Whole;
        changed[index] = value;
        return ReasonAgainst(changed);
    }

    private static string ReasonAgainst(byte[] file)
    {
        try
        {
            new XzDictionaryCheck(new MemoryStream(file)).ThrowUnlessReadable();
            return string.Empty;
        }
        catch (InvalidDataException refusal)
        {
            return refusal.Message;
        }
    }

    // A stream header, an index and a footer that gives the index's length.
    private static byte[] WithIndex(byte[] index)
    {
        byte[] padded = [.. index, .. new byte[(4 - (index.Length % 4)) % 4]];
        return [.. Whole[..BlockHeader], .. new byte[IndexStart], .. padded, 0, 0, 0, 0, (byte)((padded.Length / 4) - 1), 0, 0, 0, 0, 1, (byte)'Y', (byte)'Z'];
    }
}
