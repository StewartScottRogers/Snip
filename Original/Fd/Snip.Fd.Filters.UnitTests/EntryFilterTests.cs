namespace Snip.Fd.Filters.UnitTests;

[TestClass]
public sealed class EntryFilterTests
{
    [TestMethod]
    public void IsMatch_NoFilter_KeepsEverything()
    {
        Assert.IsTrue(new EntryFilter().IsMatch(FilterEntries.Directory("d")));
    }

    [TestMethod]
    public void IsMatch_EveryFilterMet_KeepsEntry()
    {
        EntryFilter filter = new()
        {
            Patterns = NamePattern.CreateAll(["big", "bin"], PatternSyntax.Regex, CaseMode.Smart),
            Extensions = new ExtensionFilter(["bin"]),
            Types = new TypeFilter(EntryTypes.File),
            Sizes = [new SizeConstraint(SizeComparison.AtLeast, 1000)],
            Times = [new TimeConstraint(TimeConstraintKind.ChangedBefore, FilterEntries.Noon.AddDays(1))],
        };

        Assert.IsTrue(filter.IsMatch(FilterEntries.File("big.bin", 2000)));
    }

    [TestMethod]
    public void IsMatch_PatternNotMet_DropsEntry()
    {
        EntryFilter filter = new() { Patterns = NamePattern.CreateAll(["big", "zzz"], PatternSyntax.Regex, CaseMode.Smart) };

        Assert.IsFalse(filter.IsMatch(FilterEntries.File("big.bin")));
    }

    [TestMethod]
    public void IsMatch_ASearchedPath_IsMatchedInPlaceOfTheNameButNotForTheExtension()
    {
        EntryFilter filter = new() { Patterns = NamePattern.CreateAll(["^/sub"], PatternSyntax.Regex, CaseMode.Smart), Extensions = new ExtensionFilter(["bin"]) };

        Assert.IsTrue(filter.IsMatch(FilterEntries.File("big.bin") with { SearchedPath = "/sub/big.bin" }));
        Assert.IsFalse(filter.IsMatch(FilterEntries.File("big.bin")));
        Assert.IsFalse(filter.IsMatch(FilterEntries.File("big.txt") with { SearchedPath = "/sub/big.bin" }));
    }

    [TestMethod]
    public void IsMatch_ExtensionNotMet_DropsEntry()
    {
        EntryFilter filter = new() { Extensions = new ExtensionFilter(["rs"]) };

        Assert.IsFalse(filter.IsMatch(FilterEntries.File("big.bin")));
    }

    [TestMethod]
    public void IsMatch_TypeNotMet_DropsEntry()
    {
        EntryFilter filter = new() { Types = new TypeFilter(EntryTypes.Directory) };

        Assert.IsFalse(filter.IsMatch(FilterEntries.File("big.bin")));
    }

    [TestMethod]
    public void IsMatch_SizeNotMet_DropsEntry()
    {
        EntryFilter filter = new() { Sizes = [new SizeConstraint(SizeComparison.AtLeast, 1000)] };

        Assert.IsFalse(filter.IsMatch(FilterEntries.File("small.bin", 10)));
    }

    [TestMethod]
    public void IsMatch_TimeNotMet_DropsEntry()
    {
        EntryFilter filter = new() { Times = [new TimeConstraint(TimeConstraintKind.ChangedWithin, FilterEntries.Noon.AddDays(1))] };

        Assert.IsFalse(filter.IsMatch(FilterEntries.File("old.bin")));
    }

    [TestMethod]
    public void IsMatch_OwnerMet_KeepsEntry()
    {
        EntryFilter filter = new() { Owner = new OwnerFilter(new OwnerCheck(1000, false), null) };

        Assert.IsTrue(filter.IsMatch(FilterEntries.OwnedBy(1000, 100)));
    }

    [TestMethod]
    public void IsMatch_OwnerNotMet_DropsEntry()
    {
        EntryFilter filter = new() { Owner = new OwnerFilter(new OwnerCheck(0, false), null) };

        Assert.IsFalse(filter.IsMatch(FilterEntries.OwnedBy(1000, 100)));
    }
}
