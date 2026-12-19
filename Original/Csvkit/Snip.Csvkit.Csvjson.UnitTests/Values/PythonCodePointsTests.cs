using System.Text;
using Snip.Csvkit.Csvjson.Values;

namespace Snip.Csvkit.Csvjson.UnitTests.Values;

/// <summary>A Python <c>str</c>'s code points.</summary>
[TestClass]
public sealed class PythonCodePointsTests
{
    [TestMethod]
    public void Of_PairsAndLoneSurrogates_CountsAsCPythonDoes()
    {
        string text = "a\U0001F600" + '\uD83D' + "b" + '\uDE00' + '\uD83D';

        int[] codePoints = PythonCodePoints.Of(text);

        CollectionAssert.AreEqual(new[] { 'a', 0x1F600, 0xD83D, 'b', 0xDE00, 0xD83D }, codePoints);
    }

    [TestMethod]
    public void Append_LoneSurrogateAndAstral_AppendsTheirUnits()
    {
        StringBuilder builder = new();

        PythonCodePoints.Append(builder, 0xDC00);
        PythonCodePoints.Append(builder, 0x1F600);

        Assert.AreEqual("\uDC00\U0001F600", builder.ToString());
    }
}
