namespace Snip.Duff.Verification;

[TestClass]
public sealed class ByteComparisonClusterSplitterTests
{
    private readonly FakeFiles files = new();
    private readonly StringWriter warnings = new();

    private DuffFile Add(string path, string contents)
    {
        files.Contents[path] = System.Text.Encoding.ASCII.GetBytes(contents);
        return new DuffFile(path, contents.Length);
    }

    private string[][] Split(bool quiet, params DuffFile[] candidates)
    {
        ByteComparisonClusterSplitter splitter = new(files.Open, warnings, quiet);
        return [.. splitter.Split(candidates).Select(cluster => cluster.Select(file => file.Path).ToArray())];
    }

    private static void AssertClusters(string[][] expected, string[][] actual)
    {
        Assert.AreEqual(string.Join("|", expected.Select(c => string.Join(",", c))), string.Join("|", actual.Select(c => string.Join(",", c))));
    }

    // duff 0.5.2 src/duffdriver.c process_clusters and src/dufffile.c compare_file_contents (fgetc until fc != sc).
    [TestMethod]
    public void Split_SameSizeCandidates_ClustersOnlyByteIdenticalFiles()
    {
        DuffFile a = Add("a", "hello");
        DuffFile b = Add("b", "hellp");
        DuffFile c = Add("c", "hello");

        string[][] clusters = Split(false, a, b, c);

        AssertClusters([["a", "c"]], clusters);
        Assert.AreEqual(string.Empty, warnings.ToString());
    }

    // duff 0.5.2 src/duffdriver.c process_clusters: each unreported file gathers the later files equal to it.
    [TestMethod]
    public void Split_TwoContentGroups_ReturnsClustersInFirstFileOrder()
    {
        DuffFile a = Add("a", "xx");
        DuffFile b = Add("b", "yy");
        DuffFile c = Add("c", "xx");
        DuffFile d = Add("d", "yy");

        AssertClusters([["a", "c"], ["b", "d"]], Split(false, a, b, c, d));
    }

    // duff 0.5.2 src/dufffile.c compare_files: if (first->size != second->size) return -1;
    [TestMethod]
    public void Split_DifferentSizes_ReturnsNoCluster()
    {
        DuffFile a = Add("a", "x");
        DuffFile b = Add("b", "xx");

        Assert.IsEmpty(Split(false, a, b));
    }

    // duff 0.5.2 src/dufffile.c compare_files: if (first->size == 0) return 0;
    [TestMethod]
    public void Split_EmptyFiles_ClustersWithoutOpening()
    {
        AssertClusters([["a", "b"]], Split(false, new DuffFile("a", 0), new DuffFile("b", 0)));
        Assert.IsEmpty(files.Opened);
    }

    // duff 0.5.2 src/dufffile.c compare_file_contents: if (count != first->size) return -1;
    [TestMethod]
    public void Split_FilesShorterThanTheirSize_AreNotIdentical()
    {
        files.Contents["a"] = [1, 2];
        files.Contents["b"] = [1, 2];

        Assert.IsEmpty(Split(false, new DuffFile("a", 3), new DuffFile("b", 3)));
    }

    // duff 0.5.2 src/dufffile.c compare_file_contents: warning("%s: %s", first->path, ...); first->status = INVALID;
    // and src/duffdriver.c process_clusters: if (files[first].status == INVALID) break;
    [TestMethod]
    public void Split_FirstFileCannotBeOpened_WarnsOnceAndDropsIt()
    {
        DuffFile a = new("a", 2);
        files.OpenFailures["a"] = new IOException("No such file or directory");
        DuffFile b = Add("b", "zz");
        DuffFile c = Add("c", "zz");

        string[][] clusters = Split(false, a, b, c);

        AssertClusters([["b", "c"]], clusters);
        Assert.AreEqual("duff: a: No such file or directory\n", warnings.ToString());
    }

    // duff 0.5.2 src/dufffile.c compare_file_contents: warning("%s: %s", second->path, ...); second->status = INVALID;
    [TestMethod]
    public void Split_SecondFileCannotBeOpened_WarnsAndComparesTheRest()
    {
        DuffFile a = Add("a", "zz");
        DuffFile b = new("b", 2);
        files.OpenFailures["b"] = new UnauthorizedAccessException("Permission denied");
        DuffFile c = Add("c", "zz");

        string[][] clusters = Split(false, a, b, c);

        AssertClusters([["a", "c"]], clusters);
        Assert.AreEqual("duff: b: Permission denied\n", warnings.ToString());
    }

    // duff 0.5.2 src/dufffile.c compare_file_contents: if (!quiet_flag) warning(...);
    [TestMethod]
    public void Split_Quiet_WritesNoWarning()
    {
        files.OpenFailures["a"] = new IOException("No such file or directory");

        Split(true, new DuffFile("a", 2), Add("b", "zz"));

        Assert.AreEqual(string.Empty, warnings.ToString());
    }

    // duff 0.5.2 src/dufffile.c compare_file_contents: if (ferror(first_stream)) { warning(...); first->status = INVALID; }
    [TestMethod]
    public void Split_FirstFileFailsWhileReading_WarnsAndDropsIt()
    {
        files.ReadFailures["a"] = [7];
        DuffFile b = Add("b", "\u0007\u0008");
        DuffFile c = Add("c", "\u0007\u0008");

        string[][] clusters = Split(false, new DuffFile("a", 2), b, c);

        AssertClusters([["b", "c"]], clusters);
        Assert.AreEqual("duff: a: Input/output error\n", warnings.ToString());
    }

    // duff 0.5.2 src/dufffile.c compare_file_contents: if (ferror(second_stream)) { warning(...); second->status = INVALID; }
    [TestMethod]
    public void Split_SecondFileFailsWhileReading_WarnsAndComparesTheRest()
    {
        DuffFile a = Add("a", "\u0007\u0008");
        files.ReadFailures["b"] = [7];
        DuffFile c = Add("c", "\u0007\u0008");

        string[][] clusters = Split(false, a, new DuffFile("b", 2), c);

        AssertClusters([["a", "c"]], clusters);
        Assert.AreEqual("duff: b: Input/output error\n", warnings.ToString());
    }
}
