using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Csvclean.UnitTests;

/// <summary><c>join_rows</c> and the <c>join_short_rows</c> branch of <c>checked_rows</c> (csvkit 2.2.0 <c>csvkit/cleanup.py</c> lines 12-28 and 87-112).</summary>
[TestClass]
public sealed class ShortRowJoinerTests
{
    [TestMethod]
    public void JoinRows_Rows_JoinsTheEdgeCellsWithTheSeparator()
    {
        List<object?> joined = ShortRowJoiner.JoinRows([["1", "a"], ["b", "2"], ["c"]], "|");

        CollectionAssert.AreEqual(new object?[] { "1", "a|b", "2|c" }, joined);
    }

    [TestMethod]
    public void JoinRows_EmptyLaterRow_JoinsAnEmptyCell()
    {
        CollectionAssert.AreEqual(new object?[] { "a|" }, ShortRowJoiner.JoinRows([["a"], []], "|"));
    }

    [TestMethod]
    public void JoinRows_EmptyFirstRow_IsIndexError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => ShortRowJoiner.JoinRows([[], ["a"]], "|"));

        Assert.AreEqual("IndexError", error.TypeName);
        Assert.AreEqual("list index out of range", error.Message);
    }

    [TestMethod]
    public void Take_HeldRowsTooLong_DropsTheOldestAndStopsWhenTooShort()
    {
        ShortRowJoiner joiner = new(4, "|");
        List<CleanupError> removed = [];

        IReadOnlyList<object?> first = Take(joiner, ["a", "b", "c"], removed);
        IReadOnlyList<object?> second = Take(joiner, ["d", "e", "f"], removed);
        IReadOnlyList<object?> third = Take(joiner, ["g", "h"], removed);

        CollectionAssert.AreEqual(new object?[] { "a", "b", "c" }, first.ToArray());
        CollectionAssert.AreEqual(new object?[] { "d", "e", "f" }, second.ToArray());
        CollectionAssert.AreEqual(new object?[] { "d", "e", "f|g", "h" }, third.ToArray());
        Assert.HasCount(2, removed);
    }

    [TestMethod]
    public void Take_FullRow_ForgetsTheHeldRows()
    {
        ShortRowJoiner joiner = new(2, "|");
        List<CleanupError> removed = [];

        Take(joiner, ["a"], removed);
        Take(joiner, ["x", "y"], removed);
        IReadOnlyList<object?> row = Take(joiner, ["b"], removed);

        CollectionAssert.AreEqual(new object?[] { "b" }, row.ToArray());
        Assert.IsEmpty(removed);
    }

    private static IReadOnlyList<object?> Take(ShortRowJoiner joiner, object?[] row, List<CleanupError> removed) =>
        joiner.Take(row, new CleanupError(1, row, "short"), removed.Add);
}
