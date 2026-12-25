using Snip.Eza.Metadata;

namespace Snip.Eza.Sorting.UnitTests;

[TestClass]
public sealed class EzaEntryFilterTests
{
    private const string Everything = "10.txt 9.txt a.txt B.TXT big.bin c.Txt dir.d dlnk g lnk Makefile src z.tar.gz Zed";
    private const string WithoutDirectories = "10.txt 9.txt a.txt B.TXT big.bin c.Txt dlnk lnk Makefile z.tar.gz";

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

    // Measured: -aa lists . and .. as the directories they are, so -f leaves them out, but not where it filters nothing (see the kind filters below).
    [TestMethod]
    [DataRow(true, false, false, false, false, true)]
    [DataRow(false, true, false, false, false, false)]
    [DataRow(false, true, true, false, false, false)]
    [DataRow(false, true, false, true, false, true)]
    [DataRow(true, true, false, false, false, true)]
    [DataRow(false, true, false, false, true, false)]
    [DataRow(true, true, false, false, true, false)]
    [DataRow(true, false, false, false, true, true)]
    [DataRow(false, false, false, true, true, true)]
    public void PrintsDotEntry_WithKindFilters_IsWhatEzaPrints(bool onlyDirectories, bool onlyFiles, bool showSymlinks, bool noSymlinks, bool entersDirectories, bool expected)
    {
        EzaEntryFilter filter = Filter(new EzaFilterOptions
        {
            DotFiles = DotFileVisibility.ShowWithDotAndDotDot,
            OnlyDirectories = onlyDirectories,
            OnlyFiles = onlyFiles,
            ShowSymlinks = showSymlinks,
            NoSymlinks = noSymlinks,
            EntersDirectories = entersDirectories,
        });

        Assert.AreEqual(expected, filter.PrintsDotEntry(Fixture.Directory(".")));
        Assert.AreEqual(expected, filter.PrintsDotEntry(Fixture.Directory("..")));
    }

    // Measured: in a directory reached through a link . is that link, and a relative one is filtered as one that leads nowhere.
    [TestMethod]
    [DataRow(false, false, false, true)]
    [DataRow(true, false, true, false)]
    [DataRow(false, true, false, false)]
    [DataRow(false, true, true, true)]
    public void PrintsDotEntry_OfALink_IsFilteredAsABrokenLink(bool onlyDirectories, bool onlyFiles, bool showSymlinks, bool expected)
    {
        EzaFilterOptions options = new() { DotFiles = DotFileVisibility.ShowWithDotAndDotDot, OnlyDirectories = onlyDirectories, OnlyFiles = onlyFiles, ShowSymlinks = showSymlinks };

        Assert.AreEqual(expected, Filter(options).PrintsDotEntry(Fixture.Link(".", toDirectory: false)));
        Assert.IsTrue(Filter(options with { EntersDirectories = true, OnlyFiles = true, OnlyDirectories = false }).PrintsDotEntry(Fixture.Link(".", toDirectory: false)));
    }

    [TestMethod]
    public void PrintsDotEntry_WithIgnoreGlobs_LeavesOutTheOneThatMatches()
    {
        EzaEntryFilter filter = Filter(new EzaFilterOptions { DotFiles = DotFileVisibility.ShowWithDotAndDotDot, IgnoreGlobs = IgnoreGlob.ParseList("..") });

        Assert.IsTrue(filter.PrintsDotEntry(Fixture.Directory(".")));
        Assert.IsFalse(filter.PrintsDotEntry(Fixture.Directory("..")));
    }

    [TestMethod]
    [DataRow(true, false, false, false, "dir.d g src Zed")]
    [DataRow(true, false, true, false, "dir.d dlnk g src Zed")]
    [DataRow(true, false, false, true, "dir.d g src Zed")]
    [DataRow(true, false, true, true, Everything)]
    [DataRow(false, true, false, false, "10.txt 9.txt a.txt B.TXT big.bin c.Txt Makefile z.tar.gz")]
    [DataRow(false, true, true, false, "10.txt 9.txt a.txt B.TXT big.bin c.Txt lnk Makefile z.tar.gz")]
    [DataRow(false, true, false, true, Everything)]
    [DataRow(false, true, true, true, Everything)]
    [DataRow(false, false, false, true, "10.txt 9.txt a.txt B.TXT big.bin c.Txt dir.d g Makefile src z.tar.gz Zed")]
    [DataRow(false, false, true, true, Everything)]
    [DataRow(false, false, true, false, Everything)]
    [DataRow(false, false, false, false, Everything)]
    [DataRow(true, true, false, false, Everything)]
    [DataRow(true, true, true, false, Everything)]
    [DataRow(true, true, false, true, Everything)]
    public void Apply_KindFilters_KeepWhatEzaKeeps(bool onlyDirectories, bool onlyFiles, bool showSymlinks, bool noSymlinks, string expected)
    {
        EzaFilterOptions options = new() { OnlyDirectories = onlyDirectories, OnlyFiles = onlyFiles, ShowSymlinks = showSymlinks, NoSymlinks = noSymlinks };

        IReadOnlyList<EzaEntry> kept = Filter(options).Apply(Fixture.WithHidden());

        Assert.AreEqual(expected, Fixture.Names(kept));
    }

    // Measured with -R: -f walks into every directory and prints every other name, whatever else is given; without -f nothing changes.
    [TestMethod]
    [DataRow(false, true, false, false, Everything, WithoutDirectories)]
    [DataRow(true, true, false, false, Everything, WithoutDirectories)]
    [DataRow(false, true, true, false, Everything, WithoutDirectories)]
    [DataRow(false, true, false, true, Everything, WithoutDirectories)]
    [DataRow(false, true, true, true, Everything, WithoutDirectories)]
    [DataRow(true, false, false, false, "dir.d g src Zed", "dir.d g src Zed")]
    [DataRow(true, false, true, false, "dir.d dlnk g src Zed", "dir.d dlnk g src Zed")]
    [DataRow(false, false, false, false, Everything, Everything)]
    public void KeepsAndPrints_WhereDirectoriesAreEntered_AreWhatEzaWalksAndLists(
        bool onlyDirectories, bool onlyFiles, bool showSymlinks, bool noSymlinks, string expectedKept, string expectedPrinted)
    {
        EzaEntryFilter filter = Filter(new EzaFilterOptions
        {
            OnlyDirectories = onlyDirectories,
            OnlyFiles = onlyFiles,
            ShowSymlinks = showSymlinks,
            NoSymlinks = noSymlinks,
            EntersDirectories = true,
        });

        IReadOnlyList<EzaEntry> kept = filter.Apply(Fixture.WithHidden());

        Assert.AreEqual(expectedKept, Fixture.Names(kept));
        Assert.AreEqual(expectedPrinted, Fixture.Names([.. kept.Where(filter.Prints)]));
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
