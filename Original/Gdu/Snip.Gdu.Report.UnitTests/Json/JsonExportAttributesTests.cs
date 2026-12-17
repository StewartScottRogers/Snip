namespace Snip.Gdu.Report.Json;

/// <summary><c>--output-attrs</c> as gdu 6.0.0 read it, measured: an empty list selects all, names are trimmed, an unknown or empty name fails.</summary>
[TestClass]
public sealed class JsonExportAttributesTests
{
    [TestMethod]
    public void TryParse_EmptyList_SelectsAll()
    {
        Assert.IsTrue(JsonExportAttributes.TryParse(string.Empty, out JsonExportAttributes? attributes, out string? error));

        Assert.AreEqual((JsonExportAttributes.All, null), (attributes, error));
        Assert.IsTrue(JsonExportAttributes.Known.All(attributes!.Includes));
    }

    [TestMethod]
    public void TryParse_TrimmedRepeatedNames_SelectsThem()
    {
        Assert.IsTrue(JsonExportAttributes.TryParse(" asize,asize,mtime", out JsonExportAttributes? attributes, out _));

        Assert.AreEqual("asize,mtime", string.Join(',', JsonExportAttributes.Known.Where(attributes!.Includes)));
    }

    [TestMethod]
    [DataRow("bogus", "unknown JSON output attribute \"bogus\"")]
    [DataRow("asize,,items", "unknown JSON output attribute \"\"")]
    [DataRow("ASIZE", "unknown JSON output attribute \"ASIZE\"")]
    public void TryParse_UnknownName_GivesGdusMessage(string list, string message)
    {
        Assert.IsFalse(JsonExportAttributes.TryParse(list, out JsonExportAttributes? attributes, out string? error));

        Assert.AreEqual((null, message), (attributes, error));
    }

    [TestMethod]
    public void TryParse_Null_Throws() => Assert.ThrowsExactly<ArgumentNullException>(() => JsonExportAttributes.TryParse(null!, out _, out _));
}
