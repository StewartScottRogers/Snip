namespace Snip.Miller.Options;

[TestClass]
public sealed class MillerIntegerTextTests
{
    [TestMethod]
    [DataRow("10", 10L)]
    [DataRow("+5", 5L)]
    [DataRow("-5", -5L)]
    [DataRow("0x1F", 31L)]
    [DataRow("0X1f", 31L)]
    [DataRow("0b11", 3L)]
    [DataRow("0o17", 15L)]
    [DataRow("-0x10", -16L)]
    [DataRow("0xffffffffffffffff", -1L)]
    [DataRow("9223372036854775808", long.MinValue)]
    public void TryParse_MillerInteger_GivesValue(string text, long expected)
    {
        bool parsed = MillerIntegerText.TryParse(text, out long value);

        Assert.IsTrue(parsed);
        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("x")]
    [DataRow("1e3")]
    [DataRow("1_0")]
    [DataRow(" 5")]
    [DataRow("1.0")]
    [DataRow("0x")]
    [DataRow("0b12")]
    [DataRow("0z1")]
    [DataRow("0xg")]
    [DataRow("0x10000000000000000")]
    [DataRow("18446744073709551616")]
    [DataRow("")]
    public void TryParse_NotAnInteger_Fails(string text)
    {
        Assert.IsFalse(MillerIntegerText.TryParse(text, out _));
    }
}
