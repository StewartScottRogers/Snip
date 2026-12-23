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
    [DataRow(250, " █████████████████████████▏")]
    public void Blocks_ShowsEighthsOfAColumn(int percentage, string expected) =>
        Assert.AreEqual(expected, UsageBar.Blocks(percentage));

    [TestMethod]
    [DataRow(9, " [          ] ")]
    [DataRow(91, " [######### ] ")]
    [DataRow(100, " [##########] ")]
    [DataRow(int.MaxValue, " [##########] ")]
    public void Hashes_ShowsWholeColumns(int percentage, string expected) =>
        Assert.AreEqual(expected, UsageBar.Hashes(percentage));

    [TestMethod]
    public void Blocks_PartOfNothing_EndsPastAnyScreen() => Assert.AreEqual(10_002, UsageBar.Blocks(int.MaxValue).Length);
}
