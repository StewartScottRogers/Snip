using System.Text;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>Pins counting text in code points, as CPython's <c>str</c> does.</summary>
[TestClass]
public sealed class CodePointsTests
{
    [TestMethod]
    public void Of_SurrogatePairAndLoneSurrogates_CountsCodePoints()
    {
        List<int> codePoints = CodePoints.Of("a😀\ud800x\udc00\ud800");

        CollectionAssert.AreEqual(new[] { 'a', 0x1F600, 0xD800, 'x', 0xDC00, 0xD800 }, codePoints);
    }

    [TestMethod]
    public void Append_LoneSurrogateAndAstralCodePoint_WritesThem()
    {
        StringBuilder builder = new();

        CodePoints.Append(builder, 0xD800);
        CodePoints.Append(builder, 0x1F600);

        Assert.AreEqual("\ud800😀", builder.ToString());
        Assert.AreEqual("😀", CodePoints.ToText(0x1F600));
    }
}
