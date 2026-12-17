namespace Snip.Csvkit.Csvgrep.UnitTests;

/// <summary><see cref="RowFilter"/> against <c>FilteringCSVReader.test_row</c> (csvkit 2.2.0 <c>csvkit/grep.py</c> lines 63-80).</summary>
[TestClass]
public sealed class RowFilterTests
{
    private static readonly IReadOnlyList<object?> Row = ["yes", "no"];

    [TestMethod]
    [DataRow(false, false, false)]
    [DataRow(false, true, true)]
    [DataRow(true, false, true)]
    [DataRow(true, true, false)]
    public void Passes_OneColumnMatchesAndOneDoesNot_FollowsAnyMatchAndInverse(bool anyMatch, bool inverse, bool expected)
    {
        RowFilter filter = new([0, 1], value => value == "yes", anyMatch, inverse);

        bool passes = filter.Passes(Row);

        Assert.AreEqual(expected, passes);
    }

    [TestMethod]
    [DataRow(false, false, true)]
    [DataRow(false, true, false)]
    [DataRow(true, false, false)]
    [DataRow(true, true, true)]
    public void Passes_NoTest_GivesTheAnswerOfAnEmptyPatternSet(bool anyMatch, bool inverse, bool expected)
    {
        RowFilter filter = new([0, 1], null, anyMatch, inverse);

        bool passes = filter.Passes(Row);

        Assert.AreEqual(expected, passes);
    }

    [TestMethod]
    public void Passes_RepeatedColumn_IsTestedOnce()
    {
        List<string> tested = [];
        RowFilter filter = new([1, 1], value =>
        {
            tested.Add(value);
            return true;
        }, false, false);

        filter.Passes(Row);

        Assert.HasCount(1, tested);
    }

    [TestMethod]
    public void Filter_Rows_KeepsThosePassingInOrder()
    {
        RowFilter filter = new([0], value => value.StartsWith('a'), false, false);

        List<IReadOnlyList<object?>> kept = [.. filter.Filter([["ab"], ["b"], ["ac"], []])];

        Assert.HasCount(2, kept);
        Assert.AreEqual("ac", kept[1][0]);
    }
}
