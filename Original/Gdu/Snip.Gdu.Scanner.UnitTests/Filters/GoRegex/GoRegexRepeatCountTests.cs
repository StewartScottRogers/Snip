namespace Snip.Gdu.Scanner.Filters.GoRegex;

[TestClass]
public sealed class GoRegexRepeatCountTests
{
    [TestMethod]
    [DataRow("{3}", 3, 3, 3)]
    [DataRow("{3,}", 3, -1, 4)]
    [DataRow("{3,5}x", 3, 5, 5)]
    [DataRow("{1000000000}", -1, -1, 12)]
    [DataRow("{100000000}", 100000000, 100000000, 11)]
    [DataRow("{1,1000000000}", -1, -1, 14)]
    public void TryParse_Count_GivesItsBounds(string text, int minimum, int maximum, int after)
    {
        bool parsed = GoRegexRepeatCount.TryParse(text, 0, out int least, out int most, out int end);

        Assert.IsTrue(parsed);
        Assert.AreEqual((minimum, after), (least, end));
        if (minimum >= 0)
        {
            Assert.AreEqual(maximum, most);
        }
    }

    [TestMethod]
    [DataRow("{")]
    [DataRow("{x}")]
    [DataRow("{01}")]
    [DataRow("{1")]
    [DataRow("{1,")]
    [DataRow("{1,x}")]
    [DataRow("{1,2")]
    [DataRow("{1x")]
    [DataRow("{,1}")]
    public void TryParse_NotACount_IsALiteralBrace(string text)
    {
        Assert.IsFalse(GoRegexRepeatCount.TryParse(text, 0, out _, out _, out _));
    }
}
