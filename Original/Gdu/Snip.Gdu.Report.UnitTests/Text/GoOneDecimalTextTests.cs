namespace Snip.Gdu.Report.Text;

[TestClass]
public sealed class GoOneDecimalTextTests
{
    [TestMethod]
    [DataRow(1.25, "1.2")]
    [DataRow(0.75, "0.8")]
    [DataRow(0.25, "0.2")]
    [DataRow(-1.25, "-1.2")]
    [DataRow(1.35, "1.4")]
    [DataRow(2.65, "2.6")]
    [DataRow(1.15, "1.1")]
    [DataRow(3.5, "3.5")]
    [DataRow(0.0, "0.0")]
    public void Format_Value_RoundsLikeGoPercentPointOneF(double value, string expected)
    {
        Assert.AreEqual(expected, GoOneDecimalText.Format(value));
    }
}
