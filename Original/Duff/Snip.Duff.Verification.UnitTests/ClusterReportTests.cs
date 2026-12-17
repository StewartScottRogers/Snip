namespace Snip.Duff.Verification;

[TestClass]
public sealed class ClusterReportTests
{
    private static readonly DuffFile[] Cluster = [new("a", 5), new("b", 5), new("c", 5)];

    private static string Report(ClusterReportOptions options, Func<DuffFile, byte[]>? digestOfFile = null)
    {
        ClusterReport report = new(options, digestOfFile ?? (_ => throw new InvalidOperationException("digest not expected")));
        using StringWriter output = new();
        report.Write(output, Cluster, 4);
        return output.ToString();
    }

    // duff 0.5.2 src/duffdriver.c report_cluster: header, putchar(get_field_terminator()), then each path and terminator.
    [TestMethod]
    public void Write_ThoroughDefaultFormat_PrintsHeaderThenEveryFile()
    {
        string text = Report(new(ClusterHeader.DefaultThoroughFormat, false, false));

        Assert.AreEqual("3 files in cluster 4 (5 bytes)\na\nb\nc\n", text);
    }

    // duff 0.5.2 src/duffdriver.c report_cluster: if (header_uses_digest) generate_file_digest(files);
    [TestMethod]
    public void Write_DigestFormat_PrintsFirstFilesDigest()
    {
        List<string> digested = [];

        string text = Report(new(ClusterHeader.DefaultDigestFormat, false, false), file =>
        {
            digested.Add(file.Path);
            return [0x12, 0xef];
        });

        Assert.AreEqual("3 files in cluster 4 (5 bytes, digest 12ef)\na\nb\nc\n", text);
        CollectionAssert.AreEqual(new[] { "a" }, digested);
    }

    // duff 0.5.2 src/duffdriver.c report_cluster: if (*header_format != '\0') prints the header.
    [TestMethod]
    public void Write_EmptyFormat_PrintsNoHeader()
    {
        Assert.AreEqual("a\nb\nc\n", Report(new(string.Empty, false, false)));
    }

    // duff 0.5.2 src/duffdriver.c report_cluster: if (excess_flag) for (i = 1; ...) report all but the first file.
    [TestMethod]
    public void Write_ExcessMode_PrintsAllButFirstFileAndNoHeader()
    {
        Assert.AreEqual("b\nc\n", Report(new(ClusterHeader.DefaultDigestFormat, true, false)));
    }

    // duff 0.5.2 src/duffutil.c get_field_terminator: if (null_terminate_flag) return '\0';
    [TestMethod]
    public void Write_NullTerminate_EndsHeaderAndFilesWithNull()
    {
        Assert.AreEqual("3 in 4\0a\0b\0c\0", Report(new("%n in %i", false, true)));
    }

    // duff 0.5.2 src/duffdriver.c report_cluster with excess_flag and get_field_terminator's '\0'.
    [TestMethod]
    public void Write_ExcessModeNullTerminate_EndsFilesWithNull()
    {
        Assert.AreEqual("b\0c\0", Report(new("%n", true, true)));
    }
}
