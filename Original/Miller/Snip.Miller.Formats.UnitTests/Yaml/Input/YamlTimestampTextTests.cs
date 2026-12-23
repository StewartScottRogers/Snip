namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>Each expected value was measured with mlr 6.24.0 on a computer whose own offset is none of these.</summary>
[TestClass]
public sealed class YamlTimestampTextTests
{
    [TestMethod]
    [DataRow("2020-1-2", "2020-01-02 00:00:00 +0000 UTC")]
    [DataRow("0000-1-1", "0000-01-01 00:00:00 +0000 UTC")]
    [DataRow("0000-02-29", "0000-02-29 00:00:00 +0000 UTC")]
    [DataRow("2000-2-29", "2000-02-29 00:00:00 +0000 UTC")]
    [DataRow("2020-1-2t3:4:5.120Z", "2020-01-02 03:04:05.12 +0000 UTC")]
    [DataRow("2020-1-2   3:4:5,1234567899", "2020-01-02 03:04:05.123456789 +0000 UTC")]
    [DataRow("2020-1-2 3:4:5.000", "2020-01-02 03:04:05 +0000 UTC")]
    [DataRow("2020-01-02T03:04:05+05:30", "2020-01-02 03:04:05 +0530 +0530")]
    [DataRow("2020-1-2T3:4:5-00:00", "2020-01-02 03:04:05 +0000 +0000")]
    [DataRow("2020-1-2T3:4:5+24:60", "2020-01-02 03:04:05 +2500 +2500")]
    [DataRow("2020-1-2T3:4:5.5-23:59", "2020-01-02 03:04:05.5 -2359 -2359")]
    public void Parse_Timestamps_GivesGosText(string text, string expected) => Assert.AreEqual(expected, YamlTimestampText.Parse(text)?.KeyText);

    [TestMethod]
    [DataRow("2020-02-30")]
    [DataRow("1900-02-29")]
    [DataRow("2020-0-1")]
    [DataRow("2020-13-1")]
    [DataRow("2020-1-0")]
    [DataRow("2020-010-2")]
    [DataRow("12020-1-1")]
    [DataRow("20200-1-1")]
    [DataRow("2020-1-")]
    [DataRow("2020-1-2 ")]
    [DataRow("2020-1-2 03:04")]
    [DataRow("2020-1-2 24:00:00")]
    [DataRow("2020-1-2 3:60:5")]
    [DataRow("2020-1-2 3:4:60")]
    [DataRow("2020-01-02 03:04:05Z")]
    [DataRow("2020-1-2 3:4:5+01:00")]
    [DataRow("2020-1-2T3:4:5")]
    [DataRow("2020-1-2T3:4:5.")]
    [DataRow("2020-1-2T3:4:5.Z")]
    [DataRow("2020-1-2T3:4:5+0530")]
    [DataRow("2020-1-2T3:4:5+25:00")]
    [DataRow("2020-1-2T3:4:5+24:61")]
    public void Parse_AnythingElse_GivesNull(string text) => Assert.IsNull(YamlTimestampText.Parse(text));
}
