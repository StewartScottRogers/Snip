using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats;

/// <summary>
/// The verbs that take a value's text, over arrays nested 100,000 deep, which mlr 6.24.0 reads; a walk of them that
/// calls itself ends the process in a stack overflow, which nothing can catch.
/// </summary>
[TestClass]
public sealed class DeeplyNestedValueTests
{
    private const int Levels = 100_000;

    [TestMethod]
    [DataRow("count-distinct -f a", "count", "2")]
    [DataRow("count-distinct -u -f a", "count", "2")]
    [DataRow("count -g a", "count", "2")]
    [DataRow("stats1 -a count -f x -g a", "x_count", "2")]
    [DataRow("stats1 -a count --fr ^x --gr ^a", "x_count", "2")]
    [DataRow("stats1 -a distinct_count -f a", "a_distinct_count", "1")]
    [DataRow("stats1 -a maxlen -f a", "a_maxlen", "20000000000")]
    public void Run_TwoEqualDeepValues_AreOneGroup(string arguments, string outputField, string expected)
    {
        IReadOnlyList<MillerMap> records = Run(arguments, Levels);

        Assert.HasCount(1, records);
        Assert.AreEqual(expected, records[0].Get(outputField).OutputText);
    }

    /// <summary>Its text grows with the square of the depth, so this goes less deep; the walk is the same at any depth.</summary>
    [TestMethod]
    public void Run_ModeOfDeepValues_IsTheirText()
    {
        IReadOnlyList<MillerMap> records = Run("stats1 -a mode -f a", 3_000);

        Assert.AreEqual(2 * 3_000 * 3_000, records[0].Get("a_mode").OutputText.Length);
    }

    private static IReadOnlyList<MillerMap> Run(string arguments, int levels)
    {
        List<string> argv = ["mlr", .. arguments.Split(' ')];
        VerbParseOutcome outcome = StatsVerbCatalogue.Registrations.Single(entry => entry.Name == argv[1]).ParseFlags(argv, 1);
        Assert.IsNotNull(outcome.Transformer, outcome.ErrorMessage);
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "in", FileNumber = 1 };
        RecordListSink sink = new();
        for (int number = 0; number < 2; number++)
        {
            MillerMap record = new();
            record.Put("a", NestedArrays(levels));
            record.Put("x", MillerValue.FromInt(1));
            outcome.Transformer.TransformRecord(record, context, sink);
        }

        outcome.Transformer.EndOfStream(context, sink);
        return sink.Records;
    }

    private static MillerValue NestedArrays(int levels)
    {
        MillerValue value = MillerValue.FromArray([]);
        for (int level = 1; level < levels; level++)
        {
            value = MillerValue.FromArray([value]);
        }

        return value;
    }
}
