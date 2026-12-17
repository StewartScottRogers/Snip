namespace Snip.Fzf.Query;

[TestClass]
public sealed class FzfFieldDelimiterTests
{
    [TestMethod]
    public void FromOption_Null_IsAwk()
    {
        Assert.IsTrue(FzfFieldDelimiter.FromOption(null).IsAwk);
    }

    [TestMethod]
    [DataRow("/", "/")]
    [DataRow("\\t", "\t")]
    [DataRow("(", "(")]
    [DataRow("ab", "ab")]
    [DataRow("a(", "a(")]
    [DataRow("\U0001F600", "\U0001F600")]
    public void FromOption_LiteralDelimiter_IsLiteral(string value, string literal)
    {
        FzfFieldDelimiter delimiter = FzfFieldDelimiter.FromOption(value);

        Assert.AreEqual((literal, false), (delimiter.Literal, delimiter.IsAwk));
        Assert.IsNull(delimiter.Pattern);
    }

    [TestMethod]
    public void FromOption_RegularExpression_IsAPattern()
    {
        FzfFieldDelimiter delimiter = FzfFieldDelimiter.FromOption("[0-9]+");

        Assert.AreEqual("[0-9]+", delimiter.Pattern!.ToString());
        Assert.IsNull(delimiter.Literal);
        Assert.IsFalse(delimiter.IsAwk);
    }
}
