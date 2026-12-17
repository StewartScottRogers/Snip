using Snip.Gdu.Report.Text;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>gdu 6.0.0's import (<c>-f</c>): the tree an export gives back, and the messages it printed after <c>Error: </c> for each malformed export measured.</summary>
[TestClass]
public sealed class JsonAnalysisReaderTests
{
    [TestMethod]
    public async Task Read_FixtureTExport_GivesTheScannedTreeBack()
    {
        DiskDirectory scanned = await JsonFixtures.ScanAsync(InMemoryScanTree.FixtureT(), "t");

        DiskDirectory imported = JsonFixtures.Import(JsonFixtures.FixtureTExport);

        Assert.AreEqual(Describe(scanned), Describe(imported));
        Assert.AreEqual(JsonFixtures.FixtureTExport, JsonAnalysisWriter.Write(imported, JsonExportAttributes.All, JsonFixtures.Clock));
    }

    [TestMethod]
    public void Read_DirectoryWithTotalsAndNoEntries_KeepsTheTotals()
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document("[{\"name\":\"r\"},[{\"name\":\"d\",\"gdu_asize\":7000,\"gdu_dsize\":7000,\"items\":5}]]"));

        DiskItem child = root.Children[0];
        Assert.AreEqual((7000L, 7000L, 5L), (child.ApparentSize, child.DiskUsage, child.ItemCount));
        Assert.AreEqual((7000L, 7000L, 6L), (root.ApparentSize, root.DiskUsage, root.ItemCount));
    }

    [TestMethod]
    public void Read_EmptyDirectoryPlaceholderTotals_AreRecomputed()
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document("[{\"name\":\"r\",\"dsize\":3,\"gdu_asize\":512,\"gdu_dsize\":3,\"items\":1}]"));

        Assert.AreEqual((512L, 3L, 1L), (root.ApparentSize, root.DiskUsage, root.ItemCount));
    }

    [TestMethod]
    public void Read_NcduExport_TakesDirectorySizesAsItsOwn()
    {
        DiskDirectory root = JsonFixtures.Import("[1,2,{\"progname\":\"ncdu\"},[{\"name\":\"r\"},[{\"name\":\"d\",\"asize\":7000,\"dsize\":9000},{\"name\":\"f\",\"asize\":3,\"dsize\":4}]]]");

        DiskItem child = root.Children[0];
        Assert.AreEqual((3L, 9004L, 2L), (child.ApparentSize, child.DiskUsage, child.ItemCount));
    }

    [TestMethod]
    public void Read_GduExportWithoutTotals_TakesSizesAsTotalsAndOwnUsageAsTheRest()
    {
        DiskDirectory root = JsonFixtures.Import("[1,2,{},[{\"name\":\"r\",\"asize\":50,\"dsize\":30},{\"name\":\"f\",\"asize\":3,\"dsize\":4}]]");

        Assert.AreEqual((26L, 3L, 30L), (root.OwnDiskUsage, root.ApparentSize, root.DiskUsage));
    }

    [TestMethod]
    public void Read_GduExportWithOnlyApparentSize_HasNoOwnUsage()
    {
        DiskDirectory root = JsonFixtures.Import("[1,2,[],[{\"name\":\"r\",\"asize\":50},{\"name\":\"f\",\"asize\":3,\"dsize\":4}]]");

        Assert.AreEqual((0L, 4L), (root.OwnDiskUsage, root.DiskUsage));
    }

    [TestMethod]
    public void Read_HardLinkedFiles_CountOncePerDeviceAndInode()
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document(
            "[{\"name\":\"r\"},{\"name\":\"a\",\"asize\":10,\"dsize\":10,\"ino\":7,\"hlnkc\":true},{\"name\":\"b\",\"asize\":10,\"dsize\":10,\"ino\":7,\"hlnkc\":true}," +
            "[{\"name\":\"d\",\"dev\":2},{\"name\":\"c\",\"asize\":10,\"dsize\":10,\"ino\":7}]]"));

        Assert.AreEqual((20L, 20L, 5L), (root.ApparentSize, root.DiskUsage, root.ItemCount));
        Assert.AreEqual((DiskItemFlag.HardLink, DiskItemFlag.None), (root.Children[1].Flag, ((DiskDirectory)root.Children[2]).Children[0].Flag));
        Assert.AreEqual(2UL, ((DiskFile)((DiskDirectory)root.Children[2]).Children[0]).Device);
    }

    [TestMethod]
    public void Read_ReadErrorBelow_FlagsEachDirectoryAbove()
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document("[{\"name\":\"r\"},[{\"name\":\"a\"},[{\"name\":\"b\",\"read_error\":true}]],[{\"name\":\"e\",\"read_error\":true},[{\"name\":\"g\",\"read_error\":true}]]]"));

        DiskDirectory a = (DiskDirectory)root.Children[0];
        DiskDirectory e = (DiskDirectory)root.Children[1];
        Assert.AreEqual(".!.!", string.Concat(root.Flag, ((DiskDirectory)a.Children[0]).Flag, a.Flag, e.Flag));
        Assert.IsNotNull(e.ReadError);
    }

    [TestMethod]
    public void Read_ModificationTimes_TakeTheLatestAndLeaveOutOfRangeAsZero()
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document("[{\"name\":\"r\",\"mtime\":5},{\"name\":\"f\",\"mtime\":9},{\"name\":\"g\",\"mtime\":1e300},{\"name\":\"h\",\"mtime\":-1e15}]"));

        Assert.AreEqual(9L, root.ModificationTime.ToUnixTimeSeconds());
        Assert.AreEqual((default(DateTimeOffset), default(DateTimeOffset)), (root.Children[1].ModificationTime, root.Children[2].ModificationTime));
    }

    [TestMethod]
    public void Read_NumbersAsGduReadsThem_TruncatesAndSkipsNonNumbers()
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document("[{\"name\":\"r\"},{\"name\":\"a\",\"asize\":2.9},{\"name\":\"b\",\"asize\":-5},{\"name\":\"c\",\"asize\":\"5\"},{\"name\":\"d\",\"asize\":1e400},5,null]"));

        Assert.AreEqual("2,-5,0,0", string.Join(',', root.Children.Select(child => child.ApparentSize)));
    }

    [TestMethod]
    public void Read_TopName_IsItsFullPathAsTheScannerNamesARoot()
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document("[{\"name\":\"/x/r\"},{\"name\":\"f\"}]"));

        Assert.AreEqual(("/x/r", "/x/r", "/x/r/f"), (root.Name, root.FullPath, root.Children[0].FullPath));
    }

    [TestMethod]
    public void Read_TopPathOnWindows_JoinsWithBackslashes()
    {
        JsonImportOutcome outcome = JsonAnalysisReader.Read(JsonFixtures.Document("[{\"name\":\"/x/r\"},{\"name\":\"f\"},[{\"name\":\"d\"},{\"name\":\"a\\\\b\"}]]"), windows: true);

        Assert.AreEqual("reading analysis: \\x\\r\\d: invalid file name \"a\\\\b\"", outcome.ErrorMessage);
    }

    [TestMethod]
    public void Read_RootPath_JoinsWithoutDoubledSeparator()
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document("[{\"name\":\"/\"},{\"name\":\"f\"}]"));

        Assert.AreEqual(("/", "/f"), (root.FullPath, root.Children[0].FullPath));
    }

    [TestMethod]
    public void Read_EmptyTopName_GivesEntriesTheirBareNames()
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document("[{\"name\":\"\"},{\"name\":\"f\"}]"));

        Assert.AreEqual("f", root.Children[0].FullPath);
    }

    [TestMethod]
    [DataRow("xyz", "invalid character 'x' looking for beginning of value")]
    [DataRow("{\"a\":1}", "JSON file does not contain top level array")]
    [DataRow("[1,2]", "top level array must have at least 4 items")]
    [DataRow("[1,2,{},{}]", "array of maps not found in the top level array on 4th position")]
    [DataRow("[1,2,{},[]]", "directory array is empty")]
    [DataRow("[1,2,{},[{\"name\":\"r\"}]] x", "unexpected data after top level JSON value")]
    [DataRow("[1,2,{},[{\"name\":\"r\"},", "unexpected end of JSON input")]
    [DataRow("", "unexpected end of JSON input")]
    [DataRow("[1,2,{},[{\"name\":5}]]", "directory name is not a string")]
    [DataRow("[1,2,{},[3]]", "directory item is not a map")]
    [DataRow("[1,2,{},[{\"name\":\"r\"},{\"name\":\"a/b\"}]]", "r: invalid file name \"a/b\"")]
    [DataRow("[1,2,{},[{\"name\":\"r\"},{\"name\":\"\"}]]", "r: invalid file name \"\"")]
    [DataRow("[1,2,{},[{\"name\":\"r\"},{\"name\":\".\"}]]", "r: invalid file name \".\"")]
    [DataRow("[1,2,{},[{\"name\":\"r\"},{\"name\":\"a\\u0000b\"}]]", "r: invalid file name \"a\\x00b\"")]
    [DataRow("[1,2,{},[{\"name\":\"r\"},{\"asize\":1}]]", "file name is not a string")]
    [DataRow("[1,2,{},[{\"name\":\"r\"},[{\"name\":\"..\"}]]]", "r: invalid directory name \"..\"")]
    [DataRow("[1,2,{},[{\"name\":\"r\"},[{\"name\":\"d\"},[{\"name\":\".\"}]]]]", "r/d: invalid directory name \".\"")]
    [DataRow("[1,2,{},[{\"name\":\"r\"},[{\"name\":\"d\"},[]]]]", "directory array is empty")]
    [DataRow("[1,2,{},[{\"name\":\"/x/r\"},[{\"name\":5}]]]", "/x/r: directory name is not a string")]
    [DataRow("[1,2,{},[{\"name\":\"r\"},[7]]]", "r: directory item is not a map")]
    public void Read_MalformedExport_GivesGdusMessage(string json, string message)
    {
        JsonImportOutcome outcome = JsonAnalysisReader.Read(json, windows: false);

        Assert.AreEqual(("reading analysis: " + message, null), (outcome.ErrorMessage, outcome.Root));
    }

    [TestMethod]
    public void Read_BackslashInNameOffWindows_IsAName()
    {
        DiskDirectory root = JsonFixtures.Import(JsonFixtures.Document("[{\"name\":\"r\"},{\"name\":\"a\\\\b\"}]"));

        Assert.AreEqual("a\\b", root.Children[0].Name);
    }

    [TestMethod]
    public void Read_Null_Throws() => Assert.ThrowsExactly<ArgumentNullException>(() => JsonAnalysisReader.Read(null!, windows: false));

    private static string Describe(DiskItem item) =>
        $"{item.Name}|{item.ApparentSize}|{item.DiskUsage}|{item.ItemCount}|{item.ModificationTime.ToUnixTimeSeconds()}|{item.Flag}" +
        (item is DiskDirectory directory ? "[" + string.Join(",", directory.Children.Select(Describe)) + "]" : string.Empty);
}
