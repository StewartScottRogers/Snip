namespace Snip.Gdu.Tui.Listing;

[TestClass]
public sealed class UsageBarTests
{
    [TestMethod]
    [DataRow(-2014, "{211}▏")]
    [DataRow(-100, "{21}▏")]
    [DataRow(-1, "{11}▏")]
    [DataRow(0, "           ▏")]
    [DataRow(7, " ▋         ▏")]
    [DataRow(83, " ████████▎ ▏")]
    [DataRow(99, " █████████▉▏")]
    [DataRow(100, " ██████████▏")]
    [DataRow(250, " █████████████████████████▏")]
    public void Blocks_ShowsEighthsOfAColumn(int percentage, string expected) =>
        Assert.AreEqual(expected.StartsWith('{') ? new string(' ', int.Parse(expected[1..expected.IndexOf('}')], System.Globalization.CultureInfo.InvariantCulture)) + "▏" : expected, UsageBar.Blocks(percentage));

    [TestMethod]
    [DataRow(int.MinValue, " [          ] ")]
    [DataRow(9, " [          ] ")]
    [DataRow(91, " [######### ] ")]
    [DataRow(100, " [##########] ")]
    [DataRow(int.MaxValue, " [##########] ")]
    public void Hashes_ShowsWholeColumns(int percentage, string expected) =>
        Assert.AreEqual(expected, UsageBar.Hashes(percentage));

    [TestMethod]
    [DataRow(int.MaxValue, 10_002)]
    [DataRow(int.MinValue, 10_011)]
    public void Blocks_PartOfNothing_EndsPastAnyScreen(int percentage, int width) => Assert.AreEqual(width, UsageBar.Blocks(percentage).Length);
}
