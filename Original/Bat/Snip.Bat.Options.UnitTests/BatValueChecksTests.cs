namespace Snip.Bat.Options;

[TestClass]
public sealed class BatValueChecksTests
{
    [TestMethod]
    [DataRow("0", true, 0UL)]
    [DataRow("+7", true, 7UL)]
    [DataRow("18446744073709551615", true, ulong.MaxValue)]
    [DataRow("18446744073709551616", false, 0UL)]
    [DataRow("+", false, 0UL)]
    [DataRow("", false, 0UL)]
    [DataRow("-1", false, 0UL)]
    [DataRow("1 ", false, 0UL)]
    public void TryParseUnsigned_Text_ParsesLikeRustsUsize(string text, bool expected, ulong expectedValue)
    {
        bool parsed = BatValueChecks.TryParseUnsigned(text, out ulong value);

        Assert.AreEqual(expected, parsed);
        Assert.AreEqual(expectedValue, value);
    }

    [TestMethod]
    [DataRow("80", null)]
    [DataRow("-3", null)]
    [DataRow("+0", null)]
    [DataRow("0", "terminal width cannot be zero")]
    [DataRow("+", "must be an offset or number")]
    [DataRow("-", "must be an offset or number")]
    [DataRow("", "must be an offset or number")]
    [DataRow("2147483648", "must be an offset or number")]
    [DataRow("1x", "must be an offset or number")]
    [DataRow("4\0", "must be an offset or number")]
    public void CheckTerminalWidth_Text_GivesBatsReason(string text, string? expected)
    {
        string? reason = BatValueChecks.CheckTerminalWidth(text);

        Assert.AreEqual(expected, reason);
    }

    [TestMethod]
    [DataRow("default,full,auto,plain,changes,header,header-filename,header-filesize,grid,rule,numbers,snip", null)]
    [DataRow("+numbers,-grid", null)]
    [DataRow("numbers,", "Unknown style ''")]
    [DataRow("Numbers", "Unknown style 'Numbers'")]
    public void CheckStyle_Text_GivesBatsReason(string text, string? expected)
    {
        string? reason = BatValueChecks.CheckStyle(text);

        Assert.AreEqual(expected, reason);
    }
}
