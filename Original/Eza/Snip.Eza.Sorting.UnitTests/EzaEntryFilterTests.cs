using Snip.Eza.Metadata;

namespace Snip.Eza.Sorting.UnitTests;

[TestClass]
public sealed class EzaEntryFilterTests
{
    [TestMethod]
    public void Apply_WithoutAll_LeavesOutWindowsHiddenEntries()
    {
        EzaEntry[] entries = [.. Fixture.WithHidden(), Hidden("hiddenattr")];

        IReadOnlyList<EzaEntry> kept = Filter(new EzaFilterOptions()).Apply(entries);

        Assert.AreEqual("10.txt 9.txt a.txt B.TXT big.bin c.Txt dir.d dlnk g lnk Makefile src z.tar.gz Zed", Fixture.Names(kept));
    }

    [TestMethod]
    public void Apply_OffWindows_HidesOnlyDotNames()
    {
        EzaEntry[] entries = [Fixture.File(".dot"), Fixture.File("_und"), Hidden("hiddenattr"), Fixture.File("a")];

        IReadOnlyList<EzaEntry> kept = new EzaEntryFilter(new EzaFilterOptions(), windowsRules: false, _ => false).Apply(entries);

        Assert.AreEqual("_und hiddenattr a", Fixture.Names(kept));
    }

    [TestMethod]
    [DataRow(DotFileVisibility.Show, false)]
    [DataRow(DotFileVisibility.ShowWithDotAndDotDot, true)]
    public void Apply_WithAll_KeepsHiddenEntries(DotFileVisibility visibility, bool listsDotAndDotDot)
    {
        EzaEntryFilter filter = Filter(new EzaFilterOptions { DotFiles = visibility });

        IReadOnlyList<EzaEntry> kept = filter.Apply([Fixture.File(".dot"), Fixture.File("_und"), Hidden("h")]);

        Assert.AreEqual(".dot _und h", Fixture.Names(kept));
        Assert.AreEqual(listsDotAndDotDot, filter.ListsDotAndDotDot);
    }

    [TestMethod]
    [DataRow(true, false, false, false, "dir.d g src Zed")]
    [DataRow(true, false, true, false, "dir.d dlnk g src Zed")]
    [DataRow(true, false, true, true, "dir.d g src Zed")]
    [DataRow(false, true, false, false, "10.txt 9.txt a.txt B.TXT big.bin c.Txt Makefile z.tar.gz")]
    [DataRow(false, true, true, false, "10.txt 9.txt a.txt B.TXT big.bin c.Txt lnk Makefile z.tar.gz")]
    [DataRow(false, false, false, true, "10.txt 9.txt a.txt B.TXT big.bin c.Txt dir.d g Makefile src z.tar.gz Zed")]
    [DataRow(false, false, false, false, "10.txt 9.txt a.txt B.TXT big.bin c.Txt dir.d dlnk g lnk Makefile src z.tar.gz Zed")]
    [DataRow(true, true, false, true, "10.txt 9.txt a.txt B.TXT big.bin c.Txt dir.d dlnk g lnk Makefile src z.tar.gz Zed")]
    public void Apply_KindFilters_KeepWhatEzaKeeps(bool onlyDirectories, bool onlyFiles, bool showSymlinks, bool noSymlinks, string expected)
    {
        EzaFilterOptions options = new() { OnlyDirectories = onlyDirectories, OnlyFiles = onlyFiles, ShowSymlinks = showSymlinks, NoSymlinks = noSymlinks };

        IReadOnlyList<EzaEntry> kept = Filter(options).Apply(Fixture.WithHidden());

        Assert.AreEqual(expected, Fixture.Names(kept));
    }

    [TestMethod]
    [DataRow("*.txt|Zed", "B.TXT big.bin c.Txt dir.d dlnk g lnk Makefile src z.tar.gz")]
    [DataRow("*.TXT", "10.txt 9.txt a.txt big.bin c.Txt dir.d dlnk g lnk Makefile src z.tar.gz Zed")]
    [DataRow("?.txt", "10.txt B.TXT big.bin c.Txt dir.d dlnk g lnk Makefile src z.tar.gz Zed")]
    [DataRow("", "10.txt 9.txt a.txt B.TXT big.bin c.Txt dir.d dlnk g lnk Makefile src z.tar.gz Zed")]
    public void Apply_IgnoreGlobs_LeaveOutMatchingNames(string globs, string expected)
    {
        IReadOnlyList<EzaEntry> kept = Filter(new EzaFilterOptions { IgnoreGlobs = IgnoreGlob.ParseList(globs) }).Apply(Fixture.WithHidden());

        Assert.AreEqual(expected, Fixture.Names(kept));
    }

    [TestMethod]
    [DataRow(true, "keep y.txt")]
    [DataRow(false, "keep sub x.log y.txt")]
    public void Apply_GitIgnore_LeavesOutWhatGitIgnores(bool gitIgnore, string expected)
    {
        EzaEntry[] entries = [Fixture.Directory("keep"), Fixture.Directory("sub"), Fixture.File("x.log"), Fixture.File("y.txt")];
        EzaEntryFilter filter = new(new EzaFilterOptions { GitIgnore = gitIgnore }, windowsRules: true, entry => entry.Name is "sub" or "x.log");

        Assert.AreEqual(expected, Fixture.Names(filter.Apply(entries)));
    }

    [TestMethod]
    [DataRow(false, true)]
    [DataRow(true, false)]
    public void ListsContentsOf_IsTrueForADirectoryOrLinkToOneUnlessTreatedAsFiles(bool treatAsFiles, bool expected)
    {
        EzaEntryFilter filter = Filter(new EzaFilterOptions { TreatDirectoriesAsFiles = treatAsFiles });

        Assert.AreEqual(expected, filter.ListsContentsOf(Fixture.Directory(".")));
        Assert.AreEqual(expected, filter.ListsContentsOf(Fixture.Link("dlnk", toDirectory: true)));
        Assert.IsFalse(filter.ListsContentsOf(Fixture.Link("lnk", toDirectory: false)));
        Assert.IsFalse(filter.ListsContentsOf(Fixture.File("a.txt")));
    }

    private static EzaEntryFilter Filter(EzaFilterOptions options) =>
        new(options, windowsRules: true, _ => throw new InvalidOperationException("git-ignore was not asked for"));

    private static EzaEntry Hidden(string name) =>
        new(name, new EntryMetadata(EntryKind.File, 1) { WindowsAttributes = FileAttributes.Hidden | FileAttributes.Archive });
}
