namespace Snip.Conformance;

[TestClass]
public sealed class WrittenFilesTests
{
    [TestMethod]
    public void DescribeDifferences_EqualTreesWithDifferentTimes_IsEmpty()
    {
        FixtureTreeBuilder upstream = new FixtureTreeBuilder().AddFile("out/a.csv", "a\n").AddDirectory("empty");
        FixtureTreeBuilder snip = new FixtureTreeBuilder()
            .AddDirectory("empty", DateTimeOffset.UnixEpoch).AddFile("out/a.csv", "a\n", DateTimeOffset.UnixEpoch);

        Assert.AreEqual(string.Empty, Describe(upstream, snip));
    }

    [TestMethod]
    public void DescribeDifferences_MissingFile_NamesItsPath() =>
        Assert.AreEqual(
            "file out/a.csv: missing from snip's tree\n",
            Describe(new FixtureTreeBuilder().AddFile("out/a.csv", "a"), new FixtureTreeBuilder().AddDirectory("out")));

    [TestMethod]
    public void DescribeDifferences_ExtraFile_NamesItsPath() =>
        Assert.AreEqual(
            "file out/a.csv: only in snip's tree\n",
            Describe(new FixtureTreeBuilder().AddDirectory("out"), new FixtureTreeBuilder().AddFile("out/a.csv", "a")));

    [TestMethod]
    public void DescribeDifferences_MissingEmptyFolder_NamesItsPath() =>
        Assert.AreEqual(
            "folder out/empty: missing from snip's tree\n",
            Describe(new FixtureTreeBuilder().AddDirectory("out/empty"), new FixtureTreeBuilder().AddDirectory("out")));

    [TestMethod]
    public void DescribeDifferences_DifferentBytes_NamesThePathAndShowsTheLines() =>
        Assert.AreEqual(
            "file out/a.csv: upstream 4 bytes, snip 5 bytes, first difference at byte 3, line 2\n  - b\\n\n  + b\\r\\n\n",
            Describe(new FixtureTreeBuilder().AddFile("out/a.csv", "a\nb\n"), new FixtureTreeBuilder().AddFile("out/a.csv", "a\nb\r\n")));

    [TestMethod]
    public void DescribeDifferences_FolderWhereTheUpstreamHasAFile_NamesBothKinds() =>
        Assert.AreEqual(
            "out: a file in the upstream's tree, a folder in snip's\n",
            Describe(new FixtureTreeBuilder().AddFile("out", ""), new FixtureTreeBuilder().AddDirectory("out")));

    [TestMethod]
    public void DescribeDifferences_NameOutsideAscii_IsEscaped() =>
        Assert.AreEqual(
            "file \\xc3\\xa9: only in snip's tree\n",
            Describe(new FixtureTreeBuilder(), new FixtureTreeBuilder().AddFile("\u00e9", "")));

    [TestMethod]
    public void DescribeDifferences_LineLongerThanTheLimit_IsCut()
    {
        string cut = new('x', WrittenFiles.ShownLineLength);

        string report = Describe(
            new FixtureTreeBuilder().AddFileOfSize("a", WrittenFiles.ShownLineLength + 7),
            new FixtureTreeBuilder().AddFileOfSize("a", WrittenFiles.ShownLineLength));

        Assert.AreEqual(
            $"file a: upstream 207 bytes, snip 200 bytes, first difference at byte 200, line 1\n  - {cut} ... 7 more characters\n  + {cut}\n",
            report);
    }

    [TestMethod]
    public void DescribeDifferences_MorePathsThanTheLimit_CountsTheRest()
    {
        FixtureTreeBuilder snip = new();
        for (int index = 0; index < WrittenFiles.ShownPathLimit + 3; index++)
        {
            snip.AddFile($"f{index:d2}", "");
        }

        string report = Describe(new FixtureTreeBuilder(), snip);

        Assert.AreEqual(
            string.Concat(Enumerable.Range(0, WrittenFiles.ShownPathLimit).Select(index => $"file f{index:d2}: only in snip's tree\n"))
            + "... 3 more paths differ\n",
            report);
    }

    [TestMethod]
    public void DescribeDifferences_LinksToOneFolderWithDifferentContents_ComparesOnlyTheTarget()
    {
        using TemporaryDirectory temporary = new();
        string outside = Directory.CreateDirectory(Path.Combine(temporary.RootPath, "outside")).FullName;
        string root = Directory.CreateDirectory(temporary.FixturePath).FullName;
        Directory.CreateSymbolicLink(Path.Combine(root, "link"), outside);
        WrittenFiles before = WrittenFiles.ReadFrom(root);
        File.WriteAllText(Path.Combine(outside, "a.txt"), "a");

        string report = WrittenFiles.DescribeDifferences(before, WrittenFiles.ReadFrom(root));

        Assert.AreEqual(string.Empty, report);
    }

    [TestMethod]
    public void DescribeDifferences_LinksToDifferentTargets_ShowsBothTargets()
    {
        using TemporaryDirectory temporary = new();
        string upstream = Directory.CreateDirectory(Path.Combine(temporary.RootPath, "upstream")).FullName;
        string snip = Directory.CreateDirectory(Path.Combine(temporary.RootPath, "snip")).FullName;
        File.CreateSymbolicLink(Path.Combine(upstream, "link"), "a");
        File.CreateSymbolicLink(Path.Combine(snip, "link"), "b");

        string report = WrittenFiles.DescribeDifferences(WrittenFiles.ReadFrom(upstream), WrittenFiles.ReadFrom(snip));

        Assert.AreEqual("link link: upstream 1 bytes, snip 1 bytes, first difference at byte 0, line 1\n  - a\n  + b\n", report);
    }

    private static string Describe(FixtureTreeBuilder upstream, FixtureTreeBuilder snip)
    {
        using TemporaryDirectory temporary = new();
        using FixtureTree upstreamTree = upstream.WriteTo(Path.Combine(temporary.RootPath, "upstream"));
        using FixtureTree snipTree = snip.WriteTo(Path.Combine(temporary.RootPath, "snip"));
        return WrittenFiles.DescribeDifferences(WrittenFiles.ReadFrom(upstreamTree.RootPath), WrittenFiles.ReadFrom(snipTree.RootPath));
    }
}
