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

    [TestMethod]
    [DataRow("plain", "")]
    [DataRow("bold", "^[[1m")]
    [DataRow("underline", "^[[4m")]
    [DataRow("reverse", "^[[7m")]
    [DataRow("0", "^[[0;30m")]
    [DataRow("7", "^[[0;37m")]
    [DataRow("8", "^[[1;30m")]
    [DataRow("15", "^[[1;37m")]
    [DataRow("16", "^[[1;38;5;16m")]
    [DataRow("255", "^[[1;38;5;255m")]
    [DataRow("256", "^[[1;38;5;0m")]
    [DataRow("300", "^[[1;38;5;44m")]
    [DataRow("9223372036854775807", "^[[1;38;5;255m")]
    [DataRow("+5", "^[[0;35m")]
    [DataRow("red", "^[[1;31m")]
    [DataRow("orchid", "^[[1;38;5;170m")]
    [DataRow("bold-red", "^[[1m^[[1;31m")]
    [DataRow("red-bold", "^[[1;31m^[[1m")]
    [DataRow("plain-red", "^[[1;31m")]
    [DataRow("nosuch", null)]
    [DataRow("bold-", null)]
    [DataRow("\u001b[31m", null, DisplayName = "an escape sequence")]
    public void Escapes_ColourArgument_AreTheMeasuredOnes(string argument, string? expected) =>
        Assert.AreEqual(expected?.Replace("^[", "\u001b", StringComparison.Ordinal), MillerColorNames.Escapes(argument));
}
