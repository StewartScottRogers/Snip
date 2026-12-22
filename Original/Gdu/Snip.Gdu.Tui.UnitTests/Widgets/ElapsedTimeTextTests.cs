namespace Snip.Gdu.Tui.Widgets;

[TestClass]
public sealed class ElapsedTimeTextTests
{
    [TestMethod]
    [DataRow(0.4, "0s")]
    [DataRow(2.5, "3s")]
    [DataRow(60, "1m0s")]
    [DataRow(7509, "2h5m9s")]
    public void Format_IsGosDuration(double seconds, string expected) =>
        Assert.AreEqual(expected, ElapsedTimeText.Format(TimeSpan.FromSeconds(seconds)));
}
