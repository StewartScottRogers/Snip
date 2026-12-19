namespace Snip.Gdu.Options;

[TestClass]
public sealed class GduYamlTimestampTests
{
    // Each answer was measured from gdu 6.0.0 reading "top: <text>" from its config file, where
    // yaml.v3 names the scalar !!timestamp or !!str (or !!int for 2024) in its error.
    [TestMethod]
    [DataRow("2024-1-2")]
    [DataRow("0000-02-29")]
    [DataRow("2024-01-01T10:00:00Z")]
    [DataRow("2024-01-01t1:2:3.5+01:00")]
    [DataRow("2024-01-01T10:00:00+24:00")]
    [DataRow("2024-01-01T10:00:00+01:60")]
    [DataRow("2024-01-01T10:00:00.1234567891Z")]
    [DataRow("2024-01-01T10:00:00,5Z")]
    [DataRow("2024-01-01 10:00:00.123")]
    [DataRow("2024-01-01 10:00:00,5")]
    public void IsTimestamp_GoTimeLayouts_IsTrue(string text)
    {
        Assert.IsTrue(GduYamlTimestamp.IsTimestamp(text));
    }

    [TestMethod]
    [DataRow("2024")]
    [DataRow("2024-")]
    [DataRow("2024-1")]
    [DataRow("2024-1-")]
    [DataRow("2024-001-01")]
    [DataRow("2024-13-01")]
    [DataRow("2024-00-01")]
    [DataRow("2024-01-00")]
    [DataRow("2023-02-29")]
    [DataRow("2024-01-01x")]
    [DataRow("2024-01-01T")]
    [DataRow("2024-01-01Tx")]
    [DataRow("2024-01-01T10")]
    [DataRow("2024-01-01T10:00")]
    [DataRow("2024-01-01T25:00:00Z")]
    [DataRow("2024-01-01T10:60:00Z")]
    [DataRow("2024-01-01T10:00:60Z")]
    [DataRow("2024-01-01T10:00:00")]
    [DataRow("2024-01-01T10:00:00.Z")]
    [DataRow("2024-01-01T10:00:00+0100")]
    [DataRow("2024-01-01T10:00:00*01:00")]
    [DataRow("2024-01-01T10:00:00+01-00")]
    [DataRow("2024-01-01T10:00:00+1a:00")]
    [DataRow("2024-01-01T10:00:00+25:00")]
    [DataRow("2024-01-01T10:00:00+01:61")]
    [DataRow("2024-01-01 10:00:00Z")]
    [DataRow("2024-01-01 10:00:00.")]
    public void IsTimestamp_OtherText_IsFalse(string text)
    {
        Assert.IsFalse(GduYamlTimestamp.IsTimestamp(text));
    }
}
