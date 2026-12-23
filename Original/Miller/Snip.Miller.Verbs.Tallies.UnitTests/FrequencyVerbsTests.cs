using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Tallies;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class FrequencyVerbsTests
{
    private const string Input = "x=a,y=1\nx=b,y=1\ny=7\nx=b,y=2\nx=c,y=1\nx=b,y=1\nx=c,y=1\n";

    // The 30 values 0 to 29, of which value v occurs 1 + 5v mod 3 times, in mlr's order: equal counts are not in input order.
    private const string MostFrequentOfThirty = "10 1 28 25 4 22 19 7 16 13 14 20 29 2 26 11 8 17 23 5 15 21 6 18 24 3 0 27 9 12";
    private const string LeastFrequentOfThirty = "12 27 24 3 21 18 6 15 0 9 14 20 29 26 8 11 2 17 5 23 7 4 22 19 16 25 13 1 28 10";

    [TestMethod]
    [DataRow(new[] { "-f", "x" }, "x=b,count=3\nx=c,count=2\nx=a,count=1\n", DisplayName = "one field")]
    [DataRow(new[] { "-f", "x,y", "-n", "2", "-o", "n" }, "x=b,y=1,n=2\nx=c,y=1,n=2\n", DisplayName = "two fields, -n and -o")]
    [DataRow(new[] { "-f", "x", "-b" }, "x=b\nx=c\nx=a\n", DisplayName = "-b")]
    [DataRow(new[] { "-f", "x", "-n", "-1" }, "", DisplayName = "a negative -n")]
    [DataRow(new[] { "-f", "" }, "count=7\n", DisplayName = "no field names")]
    public void Run_MostFrequent_CountsDown(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(FrequencyVerbs.MostFrequent).Run(Input, flags));

    [TestMethod]
    public void Run_LeastFrequent_CountsUp() =>
        Assert.AreEqual("x=a,count=1\nx=c,count=2\nx=b,count=3\n", new VerbTestRun(FrequencyVerbs.LeastFrequent).Run(Input, "-f", "x"));

    [TestMethod]
    public void Run_EqualCountsBeyondTwelve_ComeAsGosSortLeavesThem()
    {
        string input = string.Concat(Enumerable.Range(0, 30).SelectMany(value => Enumerable.Repeat($"x={value}\n", 1 + (value * 5 % 3))));

        Assert.AreEqual(MostFrequentOfThirty, Values(FrequencyVerbs.MostFrequent, input));
        Assert.AreEqual(LeastFrequentOfThirty, Values(FrequencyVerbs.LeastFrequent, input));
    }

    [TestMethod]
    public void Run_MoreThanTenGroups_EmitsTen() =>
        Assert.AreEqual(10, new VerbTestRun(FrequencyVerbs.MostFrequent).Run(string.Concat(Enumerable.Range(0, 11).Select(value => $"x={value}\n")), "-f", "x").Count(c => c == '\n'));

    [TestMethod]
    public void Run_Groups_GoOnWithTheContextOfTheEnd()
    {
        VerbTestRun run = new(FrequencyVerbs.MostFrequent);

        run.Run(Input, "-f", "x");

        Assert.AreSequenceEqual(new[] { 7L, 7L, 7L }, run.Contexts.Select(context => context.RecordNumber));
    }

    [TestMethod]
    [DataRow(new string[0], "mlr most-frequent: -f field names required\n")]
    [DataRow(new[] { "-f" }, "mlr most-frequent: option \"-f\" missing argument(s)\n")]
    [DataRow(new[] { "-o" }, "mlr most-frequent: option \"-o\" missing argument(s)\n")]
    [DataRow(new[] { "-n", "x" }, "mlr most-frequent: could not scan flag \"x\" argument \"x\" as int\n")]
    public void Parse_BadFlags_AreRefused(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(FrequencyVerbs.MostFrequent).Parse(flags).StandardError);

    [TestMethod]
    public void Parse_NumberFlagWithoutValue_Panics()
    {
        VerbParseResult result = new VerbTestRun(FrequencyVerbs.MostFrequent).Parse("-f", "x", "-n");

        Assert.AreEqual((2, "panic: runtime error: index out of range [5] with length 5\n"), (result.ExitCode, result.StandardError));
    }

    private static string Values(VerbEntry verb, string input) =>
        new VerbTestRun(verb).Run(input, "-f", "x", "-n", "30", "-b").Replace("x=", string.Empty, StringComparison.Ordinal).TrimEnd('\n').Replace('\n', ' ');
}
