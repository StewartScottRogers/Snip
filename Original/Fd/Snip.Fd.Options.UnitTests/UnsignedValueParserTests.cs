namespace Snip.Fd.Options;

[TestClass]
public sealed class UnsignedValueParserTests
{
    [TestMethod]
    [DataRow("0", 0UL)]
    [DataRow("+12", 12UL)]
    [DataRow("18446744073709551615", ulong.MaxValue)]
    public void TryParse_Valid_GivesNumber(string value, ulong expected)
    {
        string? problem = UnsignedValueParser.TryParse(value, out ulong number);

        Assert.IsNull(problem);
        Assert.AreEqual(expected, number);
    }

    [TestMethod]
    [DataRow("", "cannot parse integer from empty string")]
    [DataRow("+", "invalid digit found in string")]
    [DataRow("1x", "invalid digit found in string")]
    [DataRow("18446744073709551616", "number too large to fit in target type")]
    [DataRow("99999999999999999999x", "number too large to fit in target type")]
    public void TryParse_Invalid_GivesRustsMessage(string value, string expected)
    {
        string? problem = UnsignedValueParser.TryParse(value, out _);

        Assert.AreEqual(expected, problem);
    }
}
