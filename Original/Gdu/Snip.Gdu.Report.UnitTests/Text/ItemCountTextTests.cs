namespace Snip.Gdu.Report.Text;

[TestClass]
public sealed class ItemCountTextTests
{
    [TestMethod]
    [DataRow(0L, "0")]
    [DataRow(3L, "3")]
    [DataRow(999L, "999")]
    [DataRow(1000L, "1.0k")]
    [DataRow(1250L, "1.2k")]
    [DataRow(1_500_000L, "1.5M")]
    [DataRow(2_000_000_000L, "2.0G")]
    public void Format_Count_PrintsNumberOrOneDecimalWithSuffix(long count, string expected)
    {
        Assert.AreEqual(expected, ItemCountText.Format(count));
    }
}
