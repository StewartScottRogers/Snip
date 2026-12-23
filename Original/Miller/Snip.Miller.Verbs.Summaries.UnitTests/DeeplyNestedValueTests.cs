using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Summaries;

/// <summary>
/// The verbs that describe a field's distinct values, over arrays nested 100,000 deep, which mlr 6.24.0 reads; a walk of them
/// that calls itself ends the process in a stack overflow, which nothing can catch.
/// </summary>
[TestClass]
public sealed class DeeplyNestedValueTests
{
    private const int Levels = 100_000;

    [TestMethod]
    public void Describe_DeepValues_CountsAndListsTheDistinctOnes()
    {
        IReadOnlyList<MillerMap> fields = new VerbTestRun(DescribeVerb.Entry).RunOn(VerbTestRun.DeepRecords(Levels, Levels - 1, Levels));

        Assert.AreEqual("2", fields[0].Get("distinct_count").OutputText);
        Assert.HasCount(2, fields[0].Get("values").ArrayValue);
    }
}
