namespace Snip.Gdu.Options;

[TestClass]
public sealed class GoStrconvTests
{
    [TestMethod]
    [DataRow("0", 0L)]
    [DataRow("+7", 7L)]
    [DataRow("-0x1F", -31L)]
    [DataRow("0o17", 15L)]
    [DataRow("017", 15L)]
    [DataRow("0b101", 5L)]
    [DataRow("1_000", 1000L)]
    [DataRow("0x_1", 1L)]
    [DataRow("0_7", 7L)]
    [DataRow("-9223372036854775808", long.MinValue)]
    public void ParseInt_GoSyntax_Parses(string text, long expected)
    {
        Assert.IsNull(GoStrconv.ParseInt(text, out long value));
        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("", "invalid syntax")]
    [DataRow("-", "invalid syntax")]
    [DataRow("0x", "invalid syntax")]
    [DataRow("08", "invalid syntax")]
    [DataRow("_1", "invalid syntax")]
    [DataRow("1__0", "invalid syntax")]
    [DataRow("1_", "invalid syntax")]
    [DataRow("1.5", "invalid syntax")]
    [DataRow("9223372036854775808", "value out of range")]
    [DataRow("99999999999999999999x", "value out of range")]
    public void ParseInt_Bad_GivesStrconvError(string text, string reason)
    {
        Assert.AreEqual($"strconv.ParseInt: parsing {GoQuote.Quote(text)}: {reason}", GoStrconv.ParseInt(text, out _));
    }

    [TestMethod]
    public void ParseBool_GoForms_Parse()
    {
        Assert.IsNull(GoStrconv.ParseBool("T", out bool yes));
        Assert.IsNull(GoStrconv.ParseBool("0", out bool no));
        Assert.IsTrue(yes);
        Assert.IsFalse(no);
        Assert.AreEqual("strconv.ParseBool: parsing \"yes\": invalid syntax", GoStrconv.ParseBool("yes", out _));
    }
}
