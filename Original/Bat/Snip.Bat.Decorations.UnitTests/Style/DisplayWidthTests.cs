using System.Text;
using Snip.Bat.Decorations.Style;

namespace Snip.Bat.Decorations.Tests.Style;

/// <summary>Checks DisplayWidth's column counts.</summary>
[TestClass]
public sealed class DisplayWidthTests
{
    [TestMethod]
    [DataRow(0x61, 1)]
    [DataRow(0x2502, 1)]
    [DataRow(0x65E5, 2)]
    [DataRow(0xAC00, 2)]
    [DataRow(0x1F600, 2)]
    [DataRow(0x1100, 2)]
    [DataRow(0x00, 0)]
    [DataRow(0x0301, 0)]
    [DataRow(0x20DD, 0)]
    [DataRow(0x200B, 0)]
    public void Of_Rune_CountsColumns(int value, int expected)
    {
        Assert.AreEqual(expected, DisplayWidth.Of(new Rune(value)));
    }

    [TestMethod]
    public void Of_Text_SumsColumns()
    {
        Assert.AreEqual(7, DisplayWidth.Of("ab日本\u0301x"));
    }

    [TestMethod]
    public void Of_NullText_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => DisplayWidth.Of((string)null!));
    }

    [TestMethod]
    [DataRow("\u0001", 2)]
    [DataRow("\r\n", 4)]
    [DataRow("👨‍👩‍👧", 2)]
    [DataRow("👍🏽", 2)]
    [DataRow("❤️", 2)]
    [DataRow("a️", 1)]
    [DataRow("e\u0301", 1)]
    [DataRow("🇫🇷", 2)]
    public void OfGrapheme_Cluster_CountsColumnsAsBatWraps(string grapheme, int expected)
    {
        Assert.AreEqual(expected, DisplayWidth.OfGrapheme(grapheme));
    }

    [TestMethod]
    public void OfGrapheme_EmptyText_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => DisplayWidth.OfGrapheme(string.Empty));
    }
}
