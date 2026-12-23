using System.Text;

namespace Snip.Decompression.UnitTests;

/// <summary>What reading xz as a stream adds to <see cref="XzStreamTests"/>: the window's limit, and text given before an error.</summary>
[TestClass]
public sealed class XzDecoderTests
{
    [TestMethod]
    public void DecodeStream_MatchesFartherBackThan128KiB_GiveTheText()
    {
        Assert.AreEqual(CompressedFixtures.FarText, Encoding.ASCII.GetString(Decompressed.Xz(CompressedFixtures.FarXz)));
    }

    [TestMethod]
    public void DecodeStream_WindowOverTheMaximum_IsRefusedBeforeAnyText()
    {
        const uint WindowSize = 192 * 1024;
        XzDecoder refusing = new(WindowSize - 1);
        XzDecoder accepting = new(WindowSize);

        IEnumerable<ReadOnlyMemory<byte>> refused = refusing.DecodeStream(Decompressed.Input(CompressedFixtures.FarXz));

        DataErrorAssert.Is(CompressedDataError.WindowTooLarge, () => refused.First());
        Assert.HasCount(CompressedFixtures.FarText.Length, Decompressed.Join(accepting.DecodeStream(Decompressed.Input(CompressedFixtures.FarXz))));
    }

    [TestMethod]
    public void DecodeStream_TruncatedInTheData_GivesTheTextBeforeTheEnd()
    {
        // 700 of the file's 872 bytes hold the digits and most of the repetitions.
        CompressedInput input = Decompressed.Input(CompressedFixtures.FarXz[..700]);
        using MemoryStream text = new();

        DataErrorAssert.IsTruncated(() =>
        {
            foreach (ReadOnlyMemory<byte> segment in new XzDecoder().DecodeStream(input))
            {
                text.Write(segment.Span);
            }
        });

        Assert.IsGreaterThan(1024L, text.Length);
        Assert.StartsWith(Encoding.ASCII.GetString(text.ToArray()), CompressedFixtures.FarText);
    }

    [TestMethod]
    public void DecodeStream_Segments_AreSmallHoweverLongTheText()
    {
        IEnumerable<int> lengths = new XzDecoder().DecodeStream(Decompressed.Input(CompressedFixtures.TwoChunksXz)).Select(segment => segment.Length);

        Assert.IsLessThan(66_000, lengths.Max());
    }
}
