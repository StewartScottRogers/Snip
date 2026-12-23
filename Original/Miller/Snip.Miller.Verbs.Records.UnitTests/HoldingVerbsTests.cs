using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Records;

/// <summary><c>tac</c>, <c>group-by</c> and <c>group-like</c>. Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class HoldingVerbsTests
{
    private const string Input = "a=1,b=\na=,b=\nc=3\na=1,b=2\n";

    [TestMethod]
    public void Run_Tac_ReversesTheRecordsWithTheirContexts() =>
        AssertRun(TacVerb.Entry, "a=1,b=2\nc=3\na=,b=\na=1,b=\n", [4, 3, 2, 1]);

    [TestMethod]
    public void Run_GroupBy_KeepsAnEmptyValueAndDropsARecordWithoutTheField() =>
        AssertRun(GroupByVerb.Entry, "a=1,b=\na=1,b=2\na=,b=\n", [1, 4, 2], "a");

    [TestMethod]
    public void Run_GroupByTwoFields_NeedsBoth() =>
        AssertRun(GroupByVerb.Entry, "a=1,b=\na=,b=\na=1,b=2\n", [1, 2, 4], "a,b");

    [TestMethod]
    public void Run_GroupByNoField_IsOneGroupOfEveryRecord() =>
        AssertRun(GroupByVerb.Entry, Input, [1, 2, 3, 4], string.Empty);

    [TestMethod]
    public void Run_GroupLike_GroupsByNames() =>
        AssertRun(GroupLikeVerb.Entry, "a=1,b=\na=,b=\na=1,b=2\nc=3\n", [1, 2, 4, 3]);

    private static void AssertRun(VerbEntry entry, string expected, long[] expectedRecordNumbers, params string[] flags)
    {
        VerbTestRun run = new(entry);

        Assert.AreEqual(expected, run.Run(Input, flags));
        Assert.AreSequenceEqual(expectedRecordNumbers, run.Contexts.Select(context => context.RecordNumber).ToArray());
    }
}
