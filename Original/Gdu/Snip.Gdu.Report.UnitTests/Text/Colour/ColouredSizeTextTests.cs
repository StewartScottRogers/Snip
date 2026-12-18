namespace Snip.Gdu.Report.Text.Colour;

/// <summary>The painted sizes and counts of gdu 6.0.0's terminal listing, as measured on a pseudo-terminal.</summary>
[TestClass]
public sealed class ColouredSizeTextTests
{
    [TestMethod]
    public void FormatSize_Prefixed_PaintsOnlyTheNumber()
    {
        string text = ColouredSizeText.FormatSize(6000, new TextListingOptions(), BoldColourText.Escaped);

        Assert.AreEqual("\u001b[33;1m5.9\u001b[0;22m KiB", text);
    }

    [TestMethod]
    public void FormatSize_Bytes_PaintsTheNumberBeforeB()
    {
        string text = ColouredSizeText.FormatSize(300, new TextListingOptions(), BoldColourText.Escaped);

        Assert.AreEqual("\u001b[33;1m300\u001b[0;22m B", text);
    }

    [TestMethod]
    public void FormatSize_NoPrefix_PaintsTheWholeNumber()
    {
        string text = ColouredSizeText.FormatSize(6000, new TextListingOptions { NoPrefix = true }, BoldColourText.Escaped);

        Assert.AreEqual("\u001b[33;1m6000\u001b[0;22m", text);
    }

    [TestMethod]
    public void FormatSize_BlockSize_PaintsCountAndSuffix()
    {
        string text = ColouredSizeText.FormatSize(6000, new TextListingOptions { BlockSize = 1000, BlockSuffix = "kB" }, BoldColourText.Escaped);

        Assert.AreEqual("\u001b[33;1m6kB\u001b[0;22m", text);
    }

    [TestMethod]
    public void FormatSize_Plain_WritesNoEscape()
    {
        string text = ColouredSizeText.FormatSize(6000, new TextListingOptions(), BoldColourText.Plain);

        Assert.AreEqual("5.9 KiB", text);
    }

    [TestMethod]
    public void FormatItemCount_BelowAThousand_PaintsTheWholeCount()
    {
        string text = ColouredSizeText.FormatItemCount(3, BoldColourText.Escaped);

        Assert.AreEqual("\u001b[31;1m3\u001b[0;22m", text);
    }

    [TestMethod]
    public void FormatItemCount_Thousands_LeavesTheSuffixUnpainted()
    {
        string text = ColouredSizeText.FormatItemCount(1250, BoldColourText.Escaped);

        Assert.AreEqual("\u001b[31;1m1.2\u001b[0;22mk", text);
    }

    [TestMethod]
    public void FormatSize_NullOptions_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ColouredSizeText.FormatSize(1, null!, BoldColourText.Escaped));
    }

    [TestMethod]
    public void FormatSize_NullColours_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ColouredSizeText.FormatSize(1, new TextListingOptions(), null!));
    }

    [TestMethod]
    public void FormatItemCount_NullColours_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ColouredSizeText.FormatItemCount(1, null!));
    }
}
