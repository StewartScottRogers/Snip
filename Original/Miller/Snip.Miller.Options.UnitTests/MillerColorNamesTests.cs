namespace Snip.Miller.Options;

[TestClass]
public sealed class MillerColorNamesTests
{
    [TestMethod]
    [DataRow("red", true)]
    [DataRow("orchid-underline-reverse", true)]
    [DataRow("plain", true)]
    [DataRow("bold-170", true)]
    [DataRow("1000", true)]
    [DataRow("+5", true)]
    [DataRow("9223372036854775807", true)]
    [DataRow("9223372036854775808", false)]
    [DataRow("RED", false)]
    [DataRow("blink", false)]
    [DataRow("default", false)]
    [DataRow("red-", false)]
    [DataRow("-1", false)]
    [DataRow(" 5", false)]
    [DataRow("", false)]
    public void IsValid_ColourArgument_MatchesMeasuredMiller(string argument, bool expected)
    {
        Assert.AreEqual(expected, MillerColorNames.IsValid(argument));
    }
}
