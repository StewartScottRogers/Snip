namespace Snip.Conformance.Miller;

/// <summary>Compares <c>count-similar</c>, <c>fraction</c>, <c>rank</c>, <c>most-frequent</c>, <c>least-frequent</c> and <c>surv</c> with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerTalliesVerbsDifferentialTests
{
    private const string MixedTypes =
        """[{"x":{"a":1}},{"x":[1]},{"x":"s"},{"x":null},{"x":true},{"x":2},{"x":[2]},{"x":"7"},{"x":""},{"x":10},{"x":2.0},{"x":{"a":1}}]""";

    private const string Censored = "d=5,s=1\nd=3,s=0\nd=8,s=1\nd=5,s=1\nd=2.5,s=1\nd=9,s=0\nd=8,s=0\nd=7\ns=1\nd=0x4,s=2\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("count-similar", "--help")]
    [DataRow("help", "verb", "count-similar")]
    [DataRow("--icsv", "--ojson", "count-similar", "-g", "color,shape", "-o", "n", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "count-similar", "-g", "shape", "-o", "k", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "count-similar", "-g", "", "shapes.csv")]
    [DataRow("--ijsonl", "--ojson", "count-similar", "-g", "a", "sparse.jsonl")]
    [DataRow("--icsv", "--ojson", "count-similar", "-g", "shape", "then", "put", "$n=NR.FILENAME", "shapes.csv")]
    [DataRow("fraction", "--help")]
    [DataRow("--icsv", "--ojson", "fraction", "-f", "x,y", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "fraction", "-f", "x,y", "-g", "color,shape", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "fraction", "-f", "k,y", "-p", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "fraction", "-f", "k,y", "-c", "-g", "color", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "fraction", "-f", "x,y", "-p", "-c", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "fraction", "-f", "y,y", "-c", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "fraction", "-f", "", "shapes.csv")]
    [DataRow("--ijsonl", "--ojson", "fraction", "-f", "a", "-g", "a", "sparse.jsonl")]
    [DataRow("--icsv", "--ojson", "fraction", "-f", "y", "then", "put", "$n=NR", "shapes.csv", "in.csv")]
    [DataRow("rank", "--help")]
    [DataRow("--icsv", "--ojson", "rank", "-f", "x,y", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "rank", "-f", "x,shape,k", "-g", "color", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "rank", "--sorted", "-f", "x,shape", "-g", "color", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "sort", "-f", "shape", "then", "rank", "-f", "shape", "--sorted", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "rank", "-f", "shape", "--sorted", "then", "put", "$n=NR.FILENAME", "shapes.csv", "in.csv")]
    [DataRow("--icsv", "--ojson", "rank", "-f", "y", "then", "put", "$n=NR.FILENAME", "shapes.csv", "in.csv")]
    [DataRow("--ijsonl", "--ojson", "rank", "-f", "a", "-g", "a", "sparse.jsonl")]
    [DataRow("--ijsonl", "--ojson", "rank", "--sorted", "-f", "a", "-g", "a", "sparse.jsonl")]
    [DataRow("--icsv", "--ojson", "rank", "-f", "", "shapes.csv")]
    [DataRow("most-frequent", "--help")]
    [DataRow("--icsv", "--ojson", "most-frequent", "-f", "shape", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "most-frequent", "-f", "shape,color", "-n", "2", "-o", "times", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "most-frequent", "-f", "shape", "-b", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "most-frequent", "-f", "shape", "-o", "shape", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "most-frequent", "-f", "", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "most-frequent", "-f", "shape", "-n", "-1", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "most-frequent", "-f", "nosuch", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "most-frequent", "-f", "shape", "then", "put", "$n=NR", "shapes.csv")]
    [DataRow("least-frequent", "--help")]
    [DataRow("--icsv", "--ojson", "least-frequent", "-f", "shape", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "least-frequent", "-f", "k", "-n", "3", "-o", "times", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "least-frequent", "-f", "shape,color", "-b", "shapes.csv")]
    [DataRow("surv", "--help")]
    [DataRow("surv", "-d", "x", "-h")]
    [DataRow("--icsv", "--ojson", "surv", "-d", "y", "-s", "k", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "surv", "-d", "y", "-s", "k", "then", "put", "$n=NR.FILENAME", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "surv", "-d", "k", "-s", "k", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "surv", "-d", "nosuch", "-s", "k", "shapes.csv")]
    public async Task Run_Verb_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("count-similar")]
    [DataRow("count-similar", "-g")]
    [DataRow("count-similar", "-g", "a", "-o")]
    [DataRow("count-similar", "-q")]
    [DataRow("fraction")]
    [DataRow("fraction", "-f")]
    [DataRow("fraction", "-f", "a", "-g")]
    [DataRow("fraction", "-q")]
    [DataRow("--icsv", "--ojson", "fraction", "-f", "shape", "shapes.csv")]
    [DataRow("rank")]
    [DataRow("rank", "-f")]
    [DataRow("rank", "-f", "a", "-g")]
    [DataRow("rank", "-q")]
    [DataRow("most-frequent")]
    [DataRow("most-frequent", "-f")]
    [DataRow("most-frequent", "-f", "a", "-o")]
    [DataRow("most-frequent", "-f", "a", "-n", "x")]
    [DataRow("most-frequent", "-q")]
    [DataRow("least-frequent")]
    [DataRow("least-frequent", "-f")]
    [DataRow("least-frequent", "-f", "a", "-n", "1.5")]
    [DataRow("least-frequent", "-q")]
    [DataRow("surv")]
    [DataRow("surv", "-d", "a")]
    [DataRow("surv", "-s", "a")]
    [DataRow("surv", "-d", "", "-s", "a")]
    [DataRow("surv", "-d")]
    [DataRow("surv", "-d", "a", "-s")]
    [DataRow("surv", "-d", "a", "-s", "b", "--nosuch")]
    [DataRow("--icsv", "--ojson", "surv", "-d", "x", "-s", "k", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "surv", "-d", "k", "-s", "shape", "shapes.csv")]
    public async Task Run_BadFlagOrValue_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow(30, 1, DisplayName = "30 values once each")]
    [DataRow(12, 1, DisplayName = "12 values, the longest insertion sort")]
    [DataRow(13, 1, DisplayName = "13 values, the shortest quicksort")]
    [DataRow(100, 3, DisplayName = "100 values with three counts")]
    [DataRow(700, 7, DisplayName = "700 values with seven counts")]
    public async Task Run_EqualCounts_ComeInMlrsOrder(int values, int counts)
    {
        string input = string.Concat(Enumerable.Range(0, values).SelectMany(value => Enumerable.Repeat($"x=v{value}\n", 1 + (value * 5 % counts))));

        await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, "most-frequent", "-f", "x", "-n", "1000");
        await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, "least-frequent", "-f", "x", "-n", "1000");
        await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, "most-frequent", "-f", "x");
    }

    [TestMethod]
    [DataRow("rank", "-f", "x")]
    [DataRow("rank", "--sorted", "-f", "x")]
    [DataRow("count-similar", "-g", "x")]
    [DataRow("most-frequent", "-f", "x")]
    [DataRow("least-frequent", "-f", "x", "-b")]
    public async Task Run_ValuesOfEveryType_MatchMlr(params string[] verb) =>
        await MillerComparer.AssertMatchesWithInputAsync(TestContext, MixedTypes, ["--json", .. verb]);

    [TestMethod]
    [DataRow("x=3\nx=abc\nx=\nx=2\nx=true\nx=1.0\nx=1\nx=0x2\nx=Abc\n", "rank", "-f", "x")]
    [DataRow("x=1\nx=1.0\nx=1\nx=1\nx=0\n", "rank", "--sorted", "-f", "x")]
    [DataRow("x=1\nx=2\nx=3\nx=2\n", "put", "NR==2{$x=log(-1)}", "then", "rank", "-f", "x")]
    [DataRow("x=1\nx=2\nx=3\n", "put", "NR==2{$x=log(-1)}", "then", "fraction", "-f", "x")]
    [DataRow("x=1\nx=-1\n", "fraction", "-c", "-p", "-f", "x")]
    [DataRow("x=1\nx=-1\n", "fraction", "-f", "x")]
    [DataRow("x=0\nx=0\n", "fraction", "-f", "x")]
    [DataRow("x=0x10\nx=1.5\nx=\n", "fraction", "-p", "-f", "x")]
    [DataRow("x=9223372036854775807\nx=5\n", "fraction", "-c", "-f", "x")]
    [DataRow(Censored, "surv", "-d", "d", "-s", "s")]
    [DataRow("d=0,s=1\nd=-0.0,s=1\nd=3,s=1\n", "surv", "-d", "d", "-s", "s")]
    [DataRow("d=-0.0,s=1\nd=0,s=1\nd=3,s=1\n", "surv", "-d", "d", "-s", "s")]
    [DataRow("d=1,s=1\nd=2,s=1\nd=3,s=0\n", "put", "NR==2{$d=log(-1)}", "then", "surv", "-d", "d", "-s", "s")]
    [DataRow("d=1,s=1\nd=2,s=1\n", "put", "$d=log(-1)", "then", "surv", "-d", "d", "-s", "s")]
    public async Task Run_Values_MatchMlr(string input, params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, arguments)).ExitCode);

    [TestMethod]
    [DataRow("d=1,s=1\nd=,s=1\n", "surv", "-d", "d", "-s", "s")]
    [DataRow("d=1,s=abc\n", "surv", "-d", "d", "-s", "s")]
    [DataRow("x=1\nx=abc\n", "--records-per-batch", "1", "rank", "-f", "x", "then", "fraction", "-f", "x")]
    [DataRow("{\"x\":{\"a\":1,\"b\":[1,{\"c\":2}],\"d\":{},\"e\":[3,4]}}\n", "--json", "fraction", "-f", "x")]
    public async Task Run_ValueThatIsNotANumber_StopsAsMlr(string input, params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, arguments)).ExitCode);
}
