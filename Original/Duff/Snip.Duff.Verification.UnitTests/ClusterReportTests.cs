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
        string text = Report(new(ClusterHeader.DefaultThoroughFormat, false, false, false));

        Assert.AreEqual("3 files in cluster 4 (5 bytes)\na\nb\nc\n", text);
    }

    // duff 0.5.2 src/duffdriver.c report_cluster: if (header_uses_digest) generate_file_digest(files);
    [TestMethod]
    public void Write_DigestFormat_PrintsFirstFilesDigest()
    {
        List<string> digested = [];

        string text = Report(new(ClusterHeader.DefaultDigestFormat, false, false, false), file =>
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
        Assert.AreEqual("a\nb\nc\n", Report(new(string.Empty, false, false, false)));
    }

    // duff 0.5.2 src/duffdriver.c report_cluster: if (excess_flag) for (i = 1; ...) report all but the first file.
    [TestMethod]
    public void Write_ExcessMode_PrintsAllButFirstFileAndNoHeader()
    {
        Assert.AreEqual("b\nc\n", Report(new(ClusterHeader.DefaultDigestFormat, true, false, false)));
    }

    // duff 0.5.2 src/duffutil.c get_field_terminator: if (null_terminate_flag) return '\0';
    [TestMethod]
    public void Write_NullTerminate_EndsHeaderAndFilesWithNull()
    {
        Assert.AreEqual("3 in 4\0a\0b\0c\0", Report(new("%n in %i", false, true, false)));
    }

    // duff 0.5.2 src/duffdriver.c report_cluster with excess_flag and get_field_terminator's '\0'.
    [TestMethod]
    public void Write_ExcessModeNullTerminate_EndsFilesWithNull()
    {
        Assert.AreEqual("b\0c\0", Report(new("%n", true, true, false)));
    }

    // ADR-0415: duff 0.5.2 writes the names as they are everywhere. The header is the user's own text.
    [TestMethod]
    [DataRow(false, false, "\u001b[1m2\nNAME\nNAME\n")]
    [DataRow(false, true, "\u001b[1m2\0NAME\0NAME\0")]
    [DataRow(true, false, "NAME\n")]
    [DataRow(true, true, "NAME\0")]
    public void Write_NamesWithControlCharacters_AreTextOnlyWhenAsked(bool excess, bool nullTerminate, string expected)
    {
        const string Raw = "e\u001b[2J\n\u007f\u009bz";
        DuffFile[] cluster = [new(Raw, 5), new(Raw, 5)];

        foreach (bool asText in new[] { true, false })
        {
            using StringWriter output = new();
            new ClusterReport(new("\u001b[1m%n", excess, nullTerminate, asText), _ => []).Write(output, cluster, 1);

            string name = asText ? @"e\x1B[2J\x0A\x7F\x9Bz" : Raw;
            Assert.AreEqual(expected.Replace("NAME", name, StringComparison.Ordinal), output.ToString());
        }
    }
}
