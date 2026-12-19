namespace Snip.Miller.Verbs.Stats.Values;

[TestClass]
public sealed class GoFloatParserTests
{
    [TestMethod]
    [DataRow("0.5", 0.5)]
    [DataRow("-2e3", -2000.0)]
    [DataRow("+Inf", double.PositiveInfinity)]
    [DataRow("-infinity", double.NegativeInfinity)]
    [DataRow("INF", double.PositiveInfinity)]
    public void TryParse_Float_IsRead(string text, double expected)
    {
        bool parsed = GoFloatParser.TryParse(text, out double value);

        Assert.IsTrue(parsed);
        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("nan")]
    [DataRow("NaN")]
    public void TryParse_NaN_IsRead(string text)
    {
        bool parsed = GoFloatParser.TryParse(text, out double value);

        Assert.IsTrue(parsed);
        Assert.IsTrue(double.IsNaN(value));
    }

    [TestMethod]
    [DataRow("abc")]
    [DataRow("1_000")]
    [DataRow("1e999")]
    [DataRow("--inf")]
    [DataRow("-NaN")]
    [DataRow("infx")]
    [DataRow("")]
    public void TryParse_NotAFloat_IsRefused(string text)
    {
        bool parsed = GoFloatParser.TryParse(text, out _);

        Assert.IsFalse(parsed);
    }
}
