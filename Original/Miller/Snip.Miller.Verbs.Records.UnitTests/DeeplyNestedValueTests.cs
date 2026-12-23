using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Records;

/// <summary>
/// The verbs that group or match records by a value's text, over arrays nested 100,000 deep, which mlr 6.24.0 reads; a walk of them
/// that calls itself ends the process in a stack overflow, which nothing can catch.
/// </summary>
[TestClass]
public sealed class DeeplyNestedValueTests
{
    private const int Levels = 100_000;

    [TestMethod]
    public void GroupBy_DeepValues_BringsEqualOnesTogether() =>
        Assert.AreEqual("1,3,2", Numbers(new VerbTestRun(GroupByVerb.Entry).RunOn(VerbTestRun.DeepRecords(Levels, Levels - 1, Levels), "a")));

    [TestMethod]
    public void Decimate_DeepValues_CountsEqualOnesTogether() =>
        Assert.AreEqual("3", Numbers(new VerbTestRun(DecimateVerb.Entry).RunOn(VerbTestRun.DeepRecords(Levels, Levels - 1, Levels), "-n", "2", "-g", "a")));

    [TestMethod]
    public void Gap_DeepValues_PutsAnEmptyRecordWhereTheyChange() =>
        Assert.AreEqual("1,2,,3", Numbers(new VerbTestRun(GapVerb.Entry).RunOn(VerbTestRun.DeepRecords(Levels, Levels, Levels - 1), "-g", "a")));

    /// <summary>The text grows with the square of the depth, so this goes less deep; the walk is the same at any depth.</summary>
    [TestMethod]
    [DataRow(new[] { "x=2" }, "2")]
    [DataRow(new[] { "-a", @"\],2$" }, "2")]
    [DataRow(new[] { "-v", "x=2" }, "1")]
    public void Grep_DeepValues_MatchesTheirText(string[] flags, string expected) =>
        Assert.AreEqual(expected, Numbers(new VerbTestRun(GrepVerb.Entry).RunOn(VerbTestRun.DeepRecords(3_000, 3_000), flags)));

    private static string Numbers(IEnumerable<MillerMap> records) => string.Join(',', records.Select(record => record.Get("x").OutputText));
}
