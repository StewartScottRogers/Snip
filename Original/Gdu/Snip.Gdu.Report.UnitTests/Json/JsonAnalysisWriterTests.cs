using Snip.Gdu.Analysis;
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
    public async Task Write_DirectoryOnAnotherDevice_WritesDevOnThatDirectoryOnly()
    {
        DiskDirectory root = await JsonFixtures.ScanAsync(TwoDevices(), "t");

        string json = JsonAnalysisWriter.Write(root, JsonExportAttributes.All, JsonFixtures.Clock);

        Assert.AreEqual(JsonFixtures.FixtureTExport.Replace("\"items\":4,\"mtime\":1588636800}", "\"items\":4,\"mtime\":1588636800,\"dev\":18446744073709551615}", StringComparison.Ordinal), json);
    }

    [TestMethod]
    public void Write_DirectoryWithoutAKnownDevice_WritesDevZeroBeforeReadError()
    {
        string export = JsonFixtures.Document(
            "[{\"name\":\"/r\",\"dev\":70,\"gdu_asize\":0,\"gdu_dsize\":0,\"items\":2},\n" +
            "[{\"name\":\"d\",\"gdu_asize\":0,\"gdu_dsize\":0,\"items\":1,\"mtime\":100,\"dev\":0,\"read_error\":true}\n]]");

        string json = JsonAnalysisWriter.Write(JsonFixtures.Import(export), JsonExportAttributes.All, JsonFixtures.Clock);

        StringAssert.Contains(json, ",\"mtime\":100,\"dev\":0,\"read_error\":true}", StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow("-t")]
    [DataRow("--depth")]
    public async Task Write_CutTree_WritesDevWhereTheWholeTreeDoes(string cut)
    {
        DiskDirectory root = await JsonFixtures.ScanAsync(TwoDevices(), "t");
        ListingOptions options = new() { Top = cut == "-t" ? 1 : 0, Depth = cut == "--depth" ? 2 : 0, DirectorySeparator = '/' };

        string json = JsonAnalysisWriter.Write(root, JsonExportShape.Select(root, options), JsonExportAttributes.All, JsonFixtures.Clock);

        string[] withDevice = [.. json.Split('\n').Where(line => line.Contains("\"dev\":", StringComparison.Ordinal))];
        Assert.HasCount(1, withDevice);
        StringAssert.StartsWith(withDevice[0], "[{\"name\":\"a\",", StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task Write_DirectoryBelowTheRootAsTheTop_WritesNoDevOnIt()
    {
        DiskDirectory root = await JsonFixtures.ScanAsync(TwoDevices(), "t");
        DiskDirectory below = root.Children.OfType<DiskDirectory>().Single(child => child.Name == "a");

        Assert.DoesNotContain("\"dev\":", JsonAnalysisWriter.Write(below, JsonExportAttributes.All, JsonFixtures.Clock));
    }

    [TestMethod]
    public void Write_ImportedSharedUsageAndDevices_GivesTheExportBack()
    {
        string export = JsonFixtures.Document(
            "[{\"name\":\"/r\",\"gdu_asize\":20,\"gdu_dsize\":10,\"items\":5,\"mtime\":100},\n" +
            "{\"name\":\"f\",\"asize\":10,\"dsize\":4,\"shsize\":6,\"mtime\":100},\n" +
            "[{\"name\":\"d\",\"gdu_asize\":10,\"gdu_dsize\":6,\"items\":3,\"dev\":2},\n" +
            "[{\"name\":\"e\",\"gdu_asize\":10,\"gdu_dsize\":6,\"items\":2,\"dev\":0},\n" +
            "{\"name\":\"g\",\"asize\":10,\"dsize\":6}]]]");

        Assert.AreEqual(export, JsonAnalysisWriter.Write(JsonFixtures.Import(export), JsonExportAttributes.All, JsonFixtures.Clock));
    }

    [TestMethod]
    [DataRow("name,dsize", "")]
    [DataRow("name,shsize", ",\"shsize\":6")]
    [DataRow("name,dev", ",\"dev\":2")]
    public void Write_SharedUsageOrDeviceNotSelected_LeavesItOut(string list, string expected)
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document("[{\"name\":\"r\"},{\"name\":\"f\",\"asize\":10,\"dsize\":4,\"shsize\":6},[{\"name\":\"d\",\"dev\":2}]]"));
        Assert.IsTrue(JsonExportAttributes.TryParse(list, out JsonExportAttributes? attributes, out _));

        string json = JsonAnalysisWriter.Write(root, attributes!, JsonFixtures.Clock);

        Assert.AreEqual(expected, string.Concat(new[] { ",\"shsize\":6", ",\"dev\":2" }.Where(json.Contains)));
    }

    [TestMethod]
    public void Write_NullArguments_Throw()
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document("[{\"name\":\"r\"}]"));

        Assert.ThrowsExactly<ArgumentNullException>(() => JsonAnalysisWriter.Write(null!, JsonExportAttributes.All, JsonFixtures.Clock));
        Assert.ThrowsExactly<ArgumentNullException>(() => JsonAnalysisWriter.Write(root, null!, JsonFixtures.Clock));
        Assert.ThrowsExactly<ArgumentNullException>(() => JsonAnalysisWriter.Write(root, JsonExportAttributes.All, null!));
    }

    // Fixture t on device 70, with t/a and what is below it on another whose number needs all 64 bits.
    private static InMemoryScanTree TwoDevices() => InMemoryScanTree.FixtureT().LayOnDevice("/work", 70).LayOnDevice("/work/t/a", ulong.MaxValue);
}
