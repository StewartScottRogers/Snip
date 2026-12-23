using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Sampling;

/// <summary>
/// The verbs that group records by a value's text, over arrays nested 100,000 deep, which mlr 6.24.0 reads; a walk of them
/// that calls itself ends the process in a stack overflow, which nothing can catch.
/// </summary>
[TestClass]
public sealed class DeeplyNestedValueTests
{
    private const int Levels = 100_000;

    [TestMethod]
    public void Sample_DeepValues_KeepsOneRecordOfEachGroup()
    {
        IReadOnlyList<MillerMap> records = new VerbTestRun(SampleVerb.Entry).RunOn(VerbTestRun.DeepRecords(Levels, Levels - 1, Levels), "-k", "1", "-g", "a");

        Assert.HasCount(2, records);
        Assert.AreEqual("2", records[1].Get("x").OutputText);
    }
}
