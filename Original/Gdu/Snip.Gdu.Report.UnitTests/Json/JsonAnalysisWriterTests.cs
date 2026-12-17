using Snip.Gdu.Report.Text;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>gdu 6.0.0's JSON export of fixture t and its attribute selection, as measured (Gdu.md, JSON export and import).</summary>
[TestClass]
public sealed class JsonAnalysisWriterTests
{
    [TestMethod]
    public async Task Write_FixtureT_GivesMeasuredExport()
    {
        DiskDirectory root = await JsonFixtures.ScanAsync(InMemoryScanTree.FixtureT(), "t");

        string json = JsonAnalysisWriter.Write(root, JsonExportAttributes.All, JsonFixtures.Clock);

        Assert.AreEqual(JsonFixtures.FixtureTExport, json);
    }

    [TestMethod]
    public async Task Write_NameAndApparentSize_KeepsOnlyThoseAttributes()
    {
        DiskDirectory root = await JsonFixtures.ScanAsync(InMemoryScanTree.FixtureT(), "t");
        Assert.IsTrue(JsonExportAttributes.TryParse("name,asize", out JsonExportAttributes? attributes, out _));

        string json = JsonAnalysisWriter.Write(root, attributes!, JsonFixtures.Clock);

        Assert.AreEqual(
            "[1,2,{\"progname\":\"gdu\",\"progver\":\"v6.0.0\",\"timestamp\":1797514316},\n" +
            "[{\"name\":\"/work/t\",\"gdu_asize\":6301},\n" +
            "[{\"name\":\".h\",\"gdu_asize\":300},\n{\"name\":\"h.txt\",\"asize\":300}],\n" +
            "[{\"name\":\"a\",\"gdu_asize\":6000},\n{\"name\":\"one.txt\",\"asize\":1000},\n" +
            "[{\"name\":\"b\",\"gdu_asize\":5000},\n{\"name\":\"two.json\",\"asize\":5000}]],\n" +
            "[{\"name\":\"c\",\"gdu_asize\":1},\n{\"name\":\"x.yaml\",\"asize\":1}]]]\n",
            json);
    }

    [TestMethod]
    public async Task Write_FixtureTC_GivesGduMdsMeasuredExport()
    {
        DiskDirectory root = await JsonFixtures.ScanAsync(InMemoryScanTree.FixtureT(), "t/c");

        string json = JsonAnalysisWriter.Write(root, JsonExportAttributes.All, JsonFixtures.Clock);

        Assert.AreEqual(
            JsonFixtures.Document("[{\"name\":\"/work/t/c\",\"gdu_asize\":1,\"gdu_dsize\":1,\"items\":2,\"mtime\":1588636800},\n{\"name\":\"x.yaml\",\"asize\":1,\"dsize\":1,\"mtime\":1588636800}]"),
            json);
    }

    [TestMethod]
    public async Task Write_DiskSizeOnly_KeepsNameAndDiskSizes()
    {
        DiskDirectory root = await JsonFixtures.ScanAsync(InMemoryScanTree.FixtureT(), "t/c");
        Assert.IsTrue(JsonExportAttributes.TryParse("dsize", out JsonExportAttributes? attributes, out _));

        string json = JsonAnalysisWriter.Write(root, attributes!, JsonFixtures.Clock);

        Assert.AreEqual(JsonFixtures.Document("[{\"name\":\"/work/t/c\",\"gdu_dsize\":1},\n{\"name\":\"x.yaml\",\"dsize\":1}]"), json);
    }

    [TestMethod]
    public async Task Write_EmptyDirectory_EndsItsLineWithoutComma()
    {
        DiskDirectory root = await JsonFixtures.ScanAsync(new InMemoryScanTree().AddDirectory("/work/e"), "e");

        string json = JsonAnalysisWriter.Write(root, JsonExportAttributes.All, JsonFixtures.Clock);

        Assert.AreEqual(JsonFixtures.Document("[{\"name\":\"/work/e\",\"gdu_asize\":512,\"gdu_dsize\":0,\"items\":1,\"mtime\":1588636800}\n]"), json);
    }

    [TestMethod]
    public void Write_ImportedFlagsAndOwnUsage_WritesNotRegularHardLinkReadErrorAndDirectoryDsize()
    {
        string export = JsonFixtures.Document(
            "[{\"name\":\"/r\",\"dsize\":7,\"gdu_asize\":12,\"gdu_dsize\":21,\"items\":5,\"mtime\":100},\n" +
            "{\"name\":\"p\",\"asize\":2,\"dsize\":4,\"mtime\":100,\"notreg\":true},\n" +
            "{\"name\":\"h\",\"asize\":10,\"dsize\":10,\"ino\":42,\"hlnkc\":true},\n" +
            "{\"name\":\"z\"},\n" +
            "[{\"name\":\"u\",\"gdu_asize\":0,\"gdu_dsize\":0,\"items\":1,\"read_error\":true}\n]]");
        DiskDirectory root = JsonFixtures.Import(export);

        string json = JsonAnalysisWriter.Write(root, JsonExportAttributes.All, JsonFixtures.Clock);

        Assert.AreEqual(export, json);
    }

    [TestMethod]
    public void Write_HardLinkWithoutInodeOrUnselectedAttributes_LeavesThemOut()
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document("[{\"name\":\"r\"},{\"name\":\"h\",\"hlnkc\":true},{\"name\":\"p\",\"notreg\":true}]"));
        Assert.IsTrue(JsonExportAttributes.TryParse("name", out JsonExportAttributes? nameOnly, out _));

        string all = JsonAnalysisWriter.Write(root, JsonExportAttributes.All, JsonFixtures.Clock);
        string reduced = JsonAnalysisWriter.Write(root, nameOnly!, JsonFixtures.Clock);

        StringAssert.Contains(all, "{\"name\":\"h\",\"ino\":0,\"hlnkc\":true}", StringComparison.Ordinal);
        Assert.AreEqual(JsonFixtures.Document("[{\"name\":\"r\"},\n{\"name\":\"h\"},\n{\"name\":\"p\"}]"), reduced);
    }

    [TestMethod]
    public void Write_NullArguments_Throw()
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document("[{\"name\":\"r\"}]"));

        Assert.ThrowsExactly<ArgumentNullException>(() => JsonAnalysisWriter.Write(null!, JsonExportAttributes.All, JsonFixtures.Clock));
        Assert.ThrowsExactly<ArgumentNullException>(() => JsonAnalysisWriter.Write(root, null!, JsonFixtures.Clock));
        Assert.ThrowsExactly<ArgumentNullException>(() => JsonAnalysisWriter.Write(root, JsonExportAttributes.All, null!));
    }
}
