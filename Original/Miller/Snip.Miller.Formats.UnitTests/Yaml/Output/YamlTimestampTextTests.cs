namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>Each answer was measured with mlr 6.24.0: <c>mlr --ijson --oyaml cat</c> puts a timestamp in double quotes.</summary>
[TestClass]
public sealed class YamlTimestampTextTests
{
    [TestMethod]
    [DataRow("2026-12-23", true)]
    [DataRow("2026-2-3", true)]
    [DataRow("2024-02-29", true)]
    [DataRow("0000-02-29", true)]
    [DataRow("2026-12-23T01:02:03Z", true)]
    [DataRow("2026-12-23t1:2:3.5+01:00", true)]
    [DataRow("2026-12-23T01:02:03+24:60", true)]
    [DataRow("2026-12-23 01:02:03", true)]
    [DataRow("2026-12-23   1:2:3,25", true)]
    [DataRow("2026-02-30", false)]
    [DataRow("1900-02-29", false)]
    [DataRow("2026-01-00", false)]
    [DataRow("2026-13-01", false)]
    [DataRow("2026-12-23T01:02:03", false)]
    [DataRow("2026-12-23T01:02:03-25:00", false)]
    [DataRow("2026-12-23 24:00:00", false)]
    [DataRow("2026-12-23 01:02:03Z", false)]
    [DataRow("2026-12-2301:02:03", false)]
    public void IsMatch_Text_IsWhatMlrsLibraryReads(string text, bool expected) => Assert.AreEqual(expected, YamlTimestampText.IsMatch(text));
}
