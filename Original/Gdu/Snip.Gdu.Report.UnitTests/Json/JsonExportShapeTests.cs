using Snip.Gdu.Analysis;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>gdu 6.0.0's exports cut by <c>-s</c>, <c>-t</c> and <c>--depth</c>, as measured on the same trees with the pinned binary, paths and times replaced by the fixture's.</summary>
[TestClass]
public sealed class JsonExportShapeTests
{
    // Deep enough that one stack frame a level would not fit in the stack the export is written on.
    private const int DeepTreeLevels = 5000;

    private const int SmallStackBytes = 256 * 1024;

    [TestMethod]
    [DataRow(0, 0)]
    [DataRow(1, 0)]
    [DataRow(0, 1)]
    public async Task Select_Summarize_KeepsTheRootAloneWhateverElseCuts(int top, int depth)
    {
        DiskDirectory root = await JsonFixtures.ScanAsync(InMemoryScanTree.FixtureT(), "t");

        string json = Export(root, new ListingOptions { Summarize = true, Top = top, Depth = depth });

        Assert.AreEqual(JsonFixtures.Document("[{\"name\":\"/work/t\",\"gdu_asize\":6301,\"gdu_dsize\":6301,\"items\":9,\"mtime\":1588636800}\n]"), json);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    public async Task Select_Top_KeepsTheLargestFilesUnderTheirDirectoriesAndTotalsThem(int depth)
    {
        DiskDirectory root = await JsonFixtures.ScanAsync(InMemoryScanTree.FixtureT(), "t");

        string json = Export(root, new ListingOptions { Top = 2, Depth = depth });

        Assert.AreEqual(
            JsonFixtures.Document(
                "[{\"name\":\"/work/t\",\"gdu_asize\":6000,\"gdu_dsize\":6000,\"items\":5,\"mtime\":1588636800},\n" +
                "[{\"name\":\"a\",\"gdu_asize\":6000,\"gdu_dsize\":6000,\"items\":4,\"mtime\":1588636800},\n" +
                "[{\"name\":\"b\",\"gdu_asize\":5000,\"gdu_dsize\":5000,\"items\":2,\"mtime\":1588636800},\n" +
                "{\"name\":\"two.json\",\"asize\":5000,\"dsize\":5000,\"mtime\":1588636800}],\n" +
                "{\"name\":\"one.txt\",\"asize\":1000,\"dsize\":1000,\"mtime\":1588636800}]]"),
            json);
    }

    [TestMethod]
    public async Task Select_TopOfATreeWithoutFiles_WritesTheRootAsAnEmptyDirectory()
    {
        DiskDirectory root = await JsonFixtures.ScanAsync(new InMemoryScanTree().AddDirectory("/work/f/inner"), "f");

        string json = Export(root, new ListingOptions { Top = 3 });

        Assert.AreEqual(JsonFixtures.Document("[{\"name\":\"/work/f\",\"gdu_asize\":512,\"gdu_dsize\":0,\"items\":1,\"mtime\":1588636800}\n]"), json);
    }

    [TestMethod]
    public void Select_TopByApparentSize_IgnoresDiskUsage()
    {
        DiskDirectory root = Import("[{\"name\":\"/r\"},{\"name\":\"long\",\"asize\":9,\"dsize\":1},{\"name\":\"wide\",\"asize\":1,\"dsize\":9}]");

        string json = Export(root, new ListingOptions { Top = 1 });

        Assert.AreEqual(JsonFixtures.Document("[{\"name\":\"/r\",\"gdu_asize\":9,\"gdu_dsize\":1,\"items\":2},\n{\"name\":\"long\",\"asize\":9,\"dsize\":1}]"), json);
    }

    [TestMethod]
    public async Task Select_TopWithSeveralLinksToAFile_CountsItsSizeInTheFirstDirectoryWritten()
    {
        InMemoryScanTree tree = new InMemoryScanTree()
            .AddHardLink("/work/m/b/l2", 20, inode: 7)
            .AddHardLink("/work/m/c/l1", 20, inode: 7);
        DiskDirectory root = await JsonFixtures.ScanAsync(tree, "m");

        string json = Export(root, new ListingOptions { Top = 5 }, "asize,items");

        Assert.AreEqual(
            JsonFixtures.Document(
                "[{\"name\":\"/work/m\",\"gdu_asize\":20,\"items\":5},\n" +
                "[{\"name\":\"b\",\"gdu_asize\":20,\"items\":2},\n{\"name\":\"l2\",\"asize\":20}],\n" +
                "[{\"name\":\"c\",\"gdu_asize\":0,\"items\":2},\n{\"name\":\"l1\",\"asize\":20}]]"),
            json);
    }

    [TestMethod]
    public async Task Select_Depth_KeepsTheTreeToThatDepthLargestFirstWithWholeTotals()
    {
        DiskDirectory root = await JsonFixtures.ScanAsync(InMemoryScanTree.FixtureT(), "t");

        string json = Export(root, new ListingOptions { Depth = 2, ReverseSort = true });

        Assert.AreEqual(
            JsonFixtures.Document(
                "[{\"name\":\"/work/t\",\"gdu_asize\":6301,\"gdu_dsize\":6301,\"items\":9,\"mtime\":1588636800},\n" +
                "[{\"name\":\"a\",\"gdu_asize\":6000,\"gdu_dsize\":6000,\"items\":4,\"mtime\":1588636800},\n" +
                "[{\"name\":\"b\",\"gdu_asize\":5000,\"gdu_dsize\":5000,\"items\":2,\"mtime\":1588636800}\n],\n" +
                "{\"name\":\"one.txt\",\"asize\":1000,\"dsize\":1000,\"mtime\":1588636800}],\n" +
                "[{\"name\":\".h\",\"gdu_asize\":300,\"gdu_dsize\":300,\"items\":2,\"mtime\":1588636800},\n" +
                "{\"name\":\"h.txt\",\"asize\":300,\"dsize\":300,\"mtime\":1588636800}],\n" +
                "[{\"name\":\"c\",\"gdu_asize\":1,\"gdu_dsize\":1,\"items\":2,\"mtime\":1588636800},\n" +
                "{\"name\":\"x.yaml\",\"asize\":1,\"dsize\":1,\"mtime\":1588636800}]]"),
            json);
    }

    /// <summary>gdu's copies of directories leave out the directory's own disk usage and keep its read error (export.go's <c>exportedDir</c>; Windows gives a directory no disk usage, so this is from the source).</summary>
    [TestMethod]
    [DataRow(true, 0)]
    [DataRow(false, 1)]
    public void Select_Cut_LeavesOutOwnDiskUsageAndKeepsTheReadError(bool summarize, int depth)
    {
        DiskDirectory root = Import("[{\"name\":\"/r\",\"dsize\":7,\"read_error\":true}\n]");

        string json = Export(root, new ListingOptions { Summarize = summarize, Depth = depth });

        Assert.AreEqual(JsonFixtures.Document("[{\"name\":\"/r\",\"gdu_asize\":512,\"gdu_dsize\":7,\"items\":1,\"read_error\":true}\n]"), json);
    }

    [TestMethod]
    [DataRow(0, 0)]
    [DataRow(-1, -1)]
    public void Select_NothingToCut_IsTheWholeTree(int top, int depth) =>
        Assert.AreSame(JsonExportShape.Whole, JsonExportShape.Select(Import("[{\"name\":\"/r\"}]"), new ListingOptions { Top = top, Depth = depth }));

    [TestMethod]
    [DataRow(0, 0)]
    [DataRow(1, 0)]
    [DataRow(0, int.MaxValue)]
    public void Write_VeryDeepTree_NeedsNoStackForItsDepth(int top, int depth)
    {
        string nested = string.Concat(Enumerable.Repeat("[{\"name\":\"d\"},", DeepTreeLevels)) + "{\"name\":\"f\",\"asize\":1}" + new string(']', DeepTreeLevels);
        DiskDirectory? root = null;
        RunOnStackOf(256 * 1024 * 1024, () => root = Import(nested));
        string json = string.Empty;

        RunOnStackOf(SmallStackBytes, () => json = Export(root!, new ListingOptions { Top = top, Depth = depth }, "items"));

        StringAssert.StartsWith(json, JsonFixtures.Document(string.Empty)[..^2] + $"[{{\"name\":\"d\",\"items\":{DeepTreeLevels + 1}}},\n[", StringComparison.Ordinal);
        StringAssert.EndsWith(json, "[{\"name\":\"d\",\"items\":2},\n{\"name\":\"f\"}" + new string(']', DeepTreeLevels + 1) + "\n", StringComparison.Ordinal);
    }

    [TestMethod]
    public void Select_TopCancelled_StopsLookingForTheFiles()
    {
        DiskDirectory root = Import("[{\"name\":\"/r\"},{\"name\":\"f\",\"asize\":1}]");

        Assert.ThrowsExactly<OperationCanceledException>(
            () => JsonExportShape.Select(root, new ListingOptions { Top = 1 }, new CancellationToken(canceled: true)));
    }

    [TestMethod]
    public void Select_NullArguments_Throw()
    {
        DiskDirectory root = Import("[{\"name\":\"/r\"}]");

        Assert.ThrowsExactly<ArgumentNullException>(() => JsonExportShape.Select(null!, new ListingOptions()));
        Assert.ThrowsExactly<ArgumentNullException>(() => JsonExportShape.Select(root, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => JsonAnalysisWriter.Write(root, null!, JsonExportAttributes.All, JsonFixtures.Clock));
    }

    private static DiskDirectory Import(string rootArray) => JsonFixtures.Import(JsonFixtures.Document(rootArray));

    private static string Export(DiskDirectory root, ListingOptions options, string attributeList = "")
    {
        Assert.IsTrue(JsonExportAttributes.TryParse(attributeList, out JsonExportAttributes? attributes, out _));
        return JsonAnalysisWriter.Write(root, JsonExportShape.Select(root, options with { DirectorySeparator = '/' }), attributes!, JsonFixtures.Clock);
    }

    private static void RunOnStackOf(int bytes, ThreadStart action)
    {
        Thread thread = new(action, bytes);
        thread.Start();
        thread.Join();
    }
}
