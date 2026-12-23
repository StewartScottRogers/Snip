using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Tallies;

/// <summary>
/// The verbs that group, compare or refuse a value by its text, over arrays nested 100,000 deep, which mlr 6.24.0 reads; a walk of them
/// that calls itself ends the process in a stack overflow, which nothing can catch.
/// </summary>
[TestClass]
public sealed class DeeplyNestedValueTests
{
    private const int Levels = 100_000;

    private static readonly VerbEntry[] Entries = [CountSimilarVerb.Entry, FractionVerb.Entry, RankVerb.Entry, FrequencyVerbs.MostFrequent, FrequencyVerbs.LeastFrequent];

    [TestMethod]
    [DataRow("count-similar -g a", "count", "2,2,1")]
    [DataRow("fraction -f x -g a", "x_fraction", "0.25,1,0.75")]
    [DataRow("rank -f x -g a", "x_rank", "1,1,2")]
    [DataRow("rank --sorted -f x -g a", "x_rank", "1,1,2")]
    [DataRow("rank --sorted -f a", "a_rank", "1,2,3")]
    [DataRow("most-frequent -f a", "count", "2,1")]
    [DataRow("least-frequent -f a", "count", "1,2")]
    public void Run_DeepValues_EqualOnesAreOneGroup(string arguments, string outputField, string expected)
    {
        string[] argv = arguments.Split(' ');
        IReadOnlyList<MillerMap> records = new VerbTestRun(Entries.Single(entry => entry.Name == argv[0]))
            .RunOn(VerbTestRun.DeepRecords(Levels, Levels - 1, Levels), argv[1..]);

        Assert.AreEqual(expected, string.Join(',', records.Select(record => record.Get(outputField).OutputText)));
    }

    /// <summary>The message holds the text, which grows with the square of the depth, so this goes less deep; the walk is the same at any depth.</summary>
    [TestMethod]
    public void NumberOf_DeepValue_StopsWithItsText()
    {
        MillerValue deep = VerbTestRun.DeepRecords(3_000).Single().Get("a");

        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => TallyValueReader.NumberOf(deep));

        Assert.AreEqual((2 * 3_000 * 3_000) + "mlr: couldn't parse \"\" as number.".Length, exception.StandardErrorText.Length);
    }
}
