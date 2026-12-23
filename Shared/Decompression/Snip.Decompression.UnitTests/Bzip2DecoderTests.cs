using System.Security.Cryptography;
using System.Text;
using Snip.Decompression.Bzip2;

namespace Snip.Decompression.UnitTests;

/// <summary>bzip2 streams, blocks and codes, against files bzip2 1.0.8 wrote or refuses (<c>decompress.c</c>).</summary>
[TestClass]
public sealed class Bzip2DecoderTests
{
    [TestMethod]
    public void DecodeStream_FilesBzip2Wrote_GiveTheirText()
    {
        Assert.AreEqual(CompressedFixtures.SmallText, Text(CompressedFixtures.SmallBzip2));
        Assert.AreEqual(CompressedFixtures.RowsText, Text(CompressedFixtures.RowsBzip2));
    }

    [TestMethod]
    public void DecodeStream_RunsOfFourOrMoreEqualBytes_AreRepeatedByTheirCount()
    {
        Assert.AreEqual($"aaaab{new string('c', 300)}\n", Text(CompressedFixtures.RunsBzip2));
    }

    [TestMethod]
    public void DecodeStream_RandomisedBlock_IsWhatBzip2Gives()
    {
        byte[] text = Decompressed.Bzip2(CompressedFixtures.RandomisedBzip2);

        Assert.HasCount(300_000, text);
        Assert.AreEqual("1CBD7EE9BF3E27D698274434000A7C7B1E30BC69A963E2FB9CFB8B428D8D9247", Convert.ToHexString(SHA256.HashData(text)));
    }

    [TestMethod]
    public void DecodeStream_OneByteBlock_GivesTheByte()
    {
        Assert.AreEqual("a", Text(new Bzip2TestStream().ToBytes()));
    }

    [TestMethod]
    public void DecodeStream_CodeLengthsThatChange_AreFollowed()
    {
        Bzip2TestStream stream = new() { FirstCodeLength = 1, CodeLengthBits = "010" + "0" + "0", SymbolBits = "011" };

        Assert.AreEqual("a", Text(stream.ToBytes()));
    }

    [TestMethod]
    public void DecodeStream_CodeLengthThatShrinks_IsFollowed()
    {
        Bzip2TestStream stream = new() { FirstCodeLength = 3, CodeLengthBits = "110" + "0" + "0" };

        Assert.AreEqual("a", Text(stream.ToBytes()));
    }

    [TestMethod]
    public void DecodeStream_MoreSelectorsThanABlockCanUse_AreIgnored()
    {
        Bzip2TestStream stream = new() { SelectorRanks = new int[18_003] };

        Assert.AreEqual("a", Text(stream.ToBytes()));
    }

    [TestMethod]
    [DataRow("AZh9")]
    [DataRow("Bzh9")]
    [DataRow("BZ09")]
    [DataRow("BZh0")]
    [DataRow("BZh:")]
    [DataRow("BZh9a")]
    [DataRow("BZh91AY&SX")]
    [DataRow("BZh9\u0017rE9")]
    public void DecodeStream_BadMagicNumber_IsInvalidEvenWhenTruncated(string start)
    {
        DataErrorAssert.IsCorrupt(() => Decompressed.Bzip2(Encoding.Latin1.GetBytes(start)));
    }

    [TestMethod]
    public void DecodeStream_WrongCrcs_AreInvalid()
    {
        byte[] wrongBlockCrc = [.. CompressedFixtures.SmallBzip2];
        wrongBlockCrc[10] ^= 1;
        byte[] wrongStreamCrc = [.. CompressedFixtures.SmallBzip2];
        wrongStreamCrc[^2] ^= 1;

        DataErrorAssert.IsCorrupt(() => Decompressed.Bzip2(wrongBlockCrc));
        DataErrorAssert.IsCorrupt(() => Decompressed.Bzip2(wrongStreamCrc));
    }

    [TestMethod]
    public void DecodeStream_BadBlockFields_AreInvalid()
    {
        Bzip2TestStream[] streams =
        [
            new() { Origin = 1 },
            new() { UsesNoBytes = true },
            new() { CodeCount = 1 },
            new() { CodeCount = 7 },
            new() { SelectorRanks = [] },
            new() { SelectorRanks = [2] },
            new() { FirstCodeLength = 0 },
            new() { FirstCodeLength = 21 },
            new() { FirstCodeLength = 20, CodeLengthBits = "100" },
            new() { FirstCodeLength = 1, CodeLengthBits = "110" },
        ];

        foreach (Bzip2TestStream stream in streams)
        {
            DataErrorAssert.IsCorrupt(() => Decompressed.Bzip2(stream.ToBytes()));
        }
    }

    [TestMethod]
    public void DecodeStream_BitsThatAreNoCode_AreInvalid()
    {
        Bzip2TestStream stream = new() { SymbolBits = new string('1', 20) };

        DataErrorAssert.IsCorrupt(() => Decompressed.Bzip2(stream.ToBytes()));
    }

    [TestMethod]
    public void DecodeStream_MoreSymbolsThanSelectors_IsInvalid()
    {
        Bzip2TestStream stream = new() { FirstCodeLength = 1, CodeLengthBits = "0100" + "0", SymbolBits = new string('0', 51) };

        DataErrorAssert.IsCorrupt(() => Decompressed.Bzip2(stream.ToBytes()));
    }

    [TestMethod]
    [DataRow(17, DisplayName = "A run longer than the block")]
    [DataRow(22, DisplayName = "A run length longer than any block's")]
    public void DecodeStream_RunTooLong_IsInvalid(int runSymbols)
    {
        Bzip2TestStream stream = new() { SymbolBits = string.Concat(Enumerable.Repeat("01", runSymbols)) + "10" };

        DataErrorAssert.IsCorrupt(() => Decompressed.Bzip2(stream.ToBytes()));
    }

    [TestMethod]
    public void DecodeStream_AnyTruncation_IsReported()
    {
        for (int length = 0; length < CompressedFixtures.SmallBzip2.Length; length++)
        {
            byte[] truncated = CompressedFixtures.SmallBzip2[..length];
            DataErrorAssert.IsTruncated(() => Decompressed.Bzip2(truncated));
        }
    }

    [TestMethod]
    public void DecodeStream_AnyByteChanged_GivesTheTextOrAnError()
    {
        for (int index = 0; index < CompressedFixtures.RowsBzip2.Length; index++)
        {
            byte[] changed = [.. CompressedFixtures.RowsBzip2];
            changed[index] ^= (byte)(1 << (index % 8));
            try
            {
                Assert.AreEqual(CompressedFixtures.RowsText, Text(changed));
            }
            catch (CompressedDataException error)
            {
                Assert.IsTrue(error.Error is CompressedDataError.Corrupt or CompressedDataError.Truncated, $"{error.Error}");
            }
        }
    }

    [TestMethod]
    [DataRow("BZh1", true)]
    [DataRow("BZh9", true)]
    [DataRow("BZh0", false)]
    [DataRow("BZh:", false)]
    [DataRow("BZh", false)]
    [DataRow("BZ19", false)]
    public void StartsWithMagic_Bytes_NeedsABlockSize(string start, bool isStream)
    {
        Assert.AreEqual(isStream, Bzip2Decoder.StartsWithMagic(Encoding.ASCII.GetBytes(start)));
    }

    [TestMethod]
    public void Append_CheckString_IsBzip2sCrc()
    {
        Assert.AreEqual(0xFC891918u, Bzip2Crc.Append(0, "123456789"u8));
    }

    private static string Text(byte[] file) => Encoding.ASCII.GetString(Decompressed.Bzip2(file));
}
