using Snip.Bat.Decorations.Changes;

namespace Snip.Bat.Decorations.Tests.Changes;

/// <summary>Pins --diff's visible lines to bat 0.27.0's measured output.</summary>
[TestClass]
public sealed class DiffContextLinesTests
{
    private static readonly Dictionary<int, LineChange> Changes = new()
    {
        [6] = LineChange.RemovedBelow,
        [1] = LineChange.RemovedAbove,
        [2] = LineChange.Modified,
        [4] = LineChange.Added,
    };

    [TestMethod]
    [DataRow(0, "1-2 4-4 6-6")]
    [DataRow(1, "1-7")]
    [DataRow(2, "1-8")]
    [DataRow(int.MaxValue, "1-2147483647")]
    public void Ranges_Context_MergesAsBatShows(int context, string expected)
    {
        IReadOnlyList<(int First, int Last)> ranges = DiffContextLines.Ranges(Changes, context);

        Assert.AreEqual(expected, string.Join(" ", ranges.Select(range => $"{range.First}-{range.Last}")));
    }

    [TestMethod]
    public void IsShown_DefaultContext_PrintsLinesOneToEightOfNine()
    {
        IReadOnlyList<(int First, int Last)> ranges = DiffContextLines.Ranges(Changes, DiffContextLines.DefaultContext);

        Assert.IsTrue(DiffContextLines.IsShown(ranges, 1));
        Assert.IsTrue(DiffContextLines.IsShown(ranges, 8));
        Assert.IsFalse(DiffContextLines.IsShown(ranges, 9));
        Assert.IsFalse(DiffContextLines.IsShown(ranges, 0));
    }

    [TestMethod]
    public void PrintsInput_OnlyWithChanges()
    {
        Assert.IsFalse(DiffContextLines.PrintsInput(null));
        Assert.IsFalse(DiffContextLines.PrintsInput(new Dictionary<int, LineChange>()));
        Assert.IsTrue(DiffContextLines.PrintsInput(Changes));
    }

    [TestMethod]
    public void Ranges_InvalidArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => DiffContextLines.Ranges(null!, 0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => DiffContextLines.Ranges(Changes, -1));
        Assert.ThrowsExactly<ArgumentNullException>(() => DiffContextLines.IsShown(null!, 1));
    }
}
