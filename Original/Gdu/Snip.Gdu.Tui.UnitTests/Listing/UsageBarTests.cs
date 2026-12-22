namespace Snip.Gdu.Tui.Listing;

[TestClass]
public sealed class UsageBarTests
{
    [TestMethod]
    [DataRow(0, "           ▏")]
    [DataRow(7, " ▋         ▏")]
    [DataRow(83, " ████████▎ ▏")]
    [DataRow(99, " █████████▉▏")]
    [DataRow(100, " ██████████▏")]
    public void Blocks_ShowsEighthsOfAColumn(int percentage, string expected) =>
        Assert.AreEqual(expected, UsageBar.Blocks(percentage));

    [TestMethod]
    [DataRow(9, " [          ] ")]
    [DataRow(91, " [######### ] ")]
    [DataRow(100, " [##########] ")]
    public void Hashes_ShowsWholeColumns(int percentage, string expected) =>
        Assert.AreEqual(expected, UsageBar.Hashes(percentage));
}
