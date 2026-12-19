namespace Snip.Gdu.Options;

[TestClass]
public sealed class GduRfc3339Tests
{
    [TestMethod]
    [DataRow("2020-01-01T01:00:00Z")]
    [DataRow("2020-01-01T01:00:00.5Z")]
    [DataRow("2020-01-01T01:00:00-07:00")]
    [DataRow("2020-01-01T01:00:00.123+07:00")]
    public void IsTimestamp_Rfc3339Shape_IsTrue(string text)
    {
        Assert.IsTrue(GduRfc3339.IsTimestamp(text));
    }

    [TestMethod]
    [DataRow("2020-01-01")]
    [DataRow("2020-01-01X01:00:00Z")]
    [DataRow("2020-01-01T01:00:00")]
    [DataRow("2020-01-01T01:00:00.Z")]
    [DataRow("2020-01-01T01:00:00z")]
    [DataRow("2020-01-01T01:00:00+0700")]
    [DataRow("2020-01-01T01:00:00*07:00")]
    [DataRow("2020-01-01T01:00:00+07:00x")]
    public void IsTimestamp_OtherShapes_IsFalse(string text)
    {
        Assert.IsFalse(GduRfc3339.IsTimestamp(text));
    }
}
