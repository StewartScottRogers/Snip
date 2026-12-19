using Snip.Csvkit.Agate.Table;
namespace Snip.Csvkit.Agate.UnitTests.Table;

/// <summary>Python's <c>len</c>, <c>s[:stop]</c>, <c>ljust</c> and <c>rjust</c>, counted in code points.</summary>
[TestClass]
public sealed class PythonCodePointTextTests
{
    private const string Smile = "\U0001F600";

    [TestMethod]
    public void Length_SurrogatePair_CountsOne()
    {
        int length = PythonCodePointText.Length("a" + Smile);

        Assert.AreEqual(2, length);
    }

    [TestMethod]
    [DataRow(1L, "a", DisplayName = "A positive stop")]
    [DataRow(-1L, "a", DisplayName = "A negative stop counts from the end")]
    [DataRow(-9L, "", DisplayName = "A stop before the start keeps nothing")]
    [DataRow(9L, "a\U0001F600", DisplayName = "A stop past the end keeps everything")]
    public void Prefix_Stop_SlicesByCodePoint(long stop, string expected)
    {
        string prefix = PythonCodePointText.Prefix("a" + Smile, stop);

        Assert.AreEqual(expected, prefix);
    }

    [TestMethod]
    public void LeftJustify_SurrogatePair_PadsToCodePoints()
    {
        string padded = PythonCodePointText.LeftJustify(Smile, 3);

        Assert.AreEqual(Smile + "  ", padded);
    }

    [TestMethod]
    public void RightJustify_WiderText_IsKept()
    {
        string padded = PythonCodePointText.RightJustify("abc", 2);

        Assert.AreEqual("abc", padded);
    }
}
