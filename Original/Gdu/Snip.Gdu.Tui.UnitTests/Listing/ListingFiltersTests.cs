using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Listing;

[TestClass]
public sealed class ListingFiltersTests
{
    // As gdu 6.0.0 lower-cases and searches in its source; the pinned binary was run on part of these cases (ADR-0318).
    [TestMethod]
    [DataRow("GAMMA", "gamma.txt", true)]
    [DataRow("ma.t", "gamma.txt", true)]
    [DataRow("a*t", "gamma.txt", false)]
    [DataRow("(a+)+$", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa!", false)]
    [DataRow("[", "[r]a", true)]
    [DataRow("k", "\u212A.t", true)]
    [DataRow("i", "\u0130x", true)]
    [DataRow("s", "\u017F", false)]
    [DataRow("\u03A3", "\u03C3", true)]
    [DataRow("\u03A3", "\u03C2", false)]
    [DataRow("\u00E1", "a\u0301", false)]
    public void Name_IsPlainTextInAnyCase(string typed, string name, bool isLeft) =>
        Assert.AreEqual(isLeft, IsLeft(ListingFilterKind.Name, typed, name));

    [TestMethod]
    [DataRow("gz", "scan.tar.gz", true)]
    [DataRow(".gz", "scan.tar.gz", true)]
    [DataRow("tar", "scan.tar.gz", false)]
    [DataRow("tar.gz", "scan.tar.gz", false)]
    [DataRow("txt, gz", "scan.tar.gz", true)]
    [DataRow(". gz", "scan.tar.gz", true)]
    [DataRow(" .gz", "scan.tar.gz", false)]
    [DataRow("..gz", "scan.tar.gz", false)]
    [DataRow("TXT", "a.txt", true)]
    [DataRow("txt", "a.TXT", true)]
    [DataRow("cfg", ".cfg", true)]
    [DataRow("walnut", "walnut", false)]
    [DataRow(",", "walnut", false)]
    [DataRow(".", "tail.", false)]
    [DataRow("", "walnut", true)]
    public void Type_IsTheLastExtensionInAnyCase(string typed, string name, bool isLeft) =>
        Assert.AreEqual(isLeft, IsLeft(ListingFilterKind.Type, typed, name));

    [TestMethod]
    public void Type_LeavesDirectories()
    {
        DiskDirectory listed = (DiskDirectory)FixtureTree.Scan("/work/t");
        ListingFilters filters = new(new DiskItemOrder('/')) { [ListingFilterKind.Type] = "bin" };

        Assert.AreSequenceEqual(["a", "big.bin", "empty"], listed.Children.Where(filters.LeftIn(listed)).Select(item => item.Name).Order(StringComparer.Ordinal));
    }

    [TestMethod]
    public void Name_OfSeveralRoots_IsTheWholePath()
    {
        DiskDirectory top = (DiskDirectory)FixtureTree.Scan("/work/t", "/work/u");
        ListingFilters filters = new(new DiskItemOrder('/')) { [ListingFilterKind.Name] = "WORK/U" };

        Assert.AreEqual("/work/u", top.Children.Single(filters.LeftIn(top)).FullPath);
    }

    private static bool IsLeft(ListingFilterKind kind, string typed, string name)
    {
        FixtureTree disk = new();
        disk.Add("/work/u/" + name, ScanEntryKind.RegularFile, 1);
        DiskDirectory listed = (DiskDirectory)disk.ScanWith(IncludeEverythingScanFilter.Instance, "/work/u").Root!;
        ListingFilters filters = new(new DiskItemOrder('/')) { [kind] = typed };
        return listed.Children.Where(filters.LeftIn(listed)).Any(item => item.Name == name);
    }
}
