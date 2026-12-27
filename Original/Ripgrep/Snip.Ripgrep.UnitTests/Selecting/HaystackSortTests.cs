using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep.Selecting;

[TestClass]
public sealed class HaystackSortTests
{
    [TestMethod]
    public void NeedsEveryFile_OnlyForOrdersTheWalkCannotGive()
    {
        Assert.IsFalse(HaystackSort.NeedsEveryFile(null));
        Assert.IsFalse(HaystackSort.NeedsEveryFile(new RipgrepSort(RipgrepSortKey.Path, Reverse: false)));
        Assert.IsTrue(HaystackSort.NeedsEveryFile(new RipgrepSort(RipgrepSortKey.Path, Reverse: true)));
        Assert.IsTrue(HaystackSort.NeedsEveryFile(new RipgrepSort(RipgrepSortKey.Modified, Reverse: false)));
    }

    [TestMethod]
    public void ByName_NameNotUtf8_SortsByItsBytes() =>
        Assert.IsGreaterThan(0, PathOrder.ByName.Compare("bad\uDCFF", "bad\uFFFD"));

    [TestMethod]
    public void Sort_ReversedPaths_ComparesNameByName()
    {
        char separator = Path.DirectorySeparatorChar;
        string[] paths = [$"a{separator}b", "a-b", "a", $"a{separator}B"];

        IEnumerable<string> sorted = HaystackSort.Sort(paths.Select(path => new Haystack(path, string.Empty, false)), new RipgrepSort(RipgrepSortKey.Path, Reverse: true)).Select(file => file.Path);

        CollectionAssert.AreEqual(new[] { "a-b", $"a{separator}b", $"a{separator}B", "a" }, sorted.ToArray());
    }
}
