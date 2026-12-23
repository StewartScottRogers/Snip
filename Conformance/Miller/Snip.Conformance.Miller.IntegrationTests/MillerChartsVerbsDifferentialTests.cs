namespace Snip.Conformance.Miller;

/// <summary>Compares <c>bar</c>, <c>histogram</c> and <c>sparkline</c> with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerChartsVerbsDifferentialTests
{
    private const string Mixed = "a=1\na=\na=3\na=0x4\na=-1\na=4.5\nb=2\n";

    private const string EveryType = """[{"a":null},{"a":1},{"a":true},{"a":{"b":31}},{"a":"7"},{"a":[1,{}]},{"a":"s"}]""";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("bar", "--help")]
    [DataRow("help", "verb", "bar")]
    [DataRow("--icsv", "--opprint", "bar", "-f", "x,y", "--lo", "0", "--hi", "20", "shapes.csv")]
    [DataRow("--icsv", "--oxtab", "bar", "-f", "x,y,color,nosuch", "--auto", "-w", "10", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "bar", "-f", "y", "-c", "+", "-x", "!", "-b", "_", "-w", "5", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "bar", "-f", "y", "-c", "", "-x", "ab", "-b", "xyz", "-w", "5", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "bar", "-f", "", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "bar", "-f", "y", "--auto", "then", "put", "$n=NR.FILENAME", "shapes.csv", "in.csv")]
    [DataRow("--ijsonl", "--ojson", "bar", "-f", "a,c", "--hi", "8", "-w", "1", "sparse.jsonl")]
    [DataRow("--icsv", "--ojson", "bar", "-f", "color", "-w", "-1", "shapes.csv")]
    [DataRow("histogram", "--help")]
    [DataRow("help", "verb", "histogram")]
    [DataRow("--icsv", "--ojson", "histogram", "-f", "x,y", "--lo", "0", "--hi", "20", "--nbins", "4", "shapes.csv")]
    [DataRow("--icsv", "--opprint", "histogram", "-f", "x,y", "--lo", "0", "--hi", "20", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "histogram", "-f", "x,y", "--auto", "--nbins", "4", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "histogram", "-f", "x,y", "--auto", "--nbins", "4", "-o", "p_", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "histogram", "-f", "x,y", "--auto", "-s", "-o", "p_", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "histogram", "-f", "x,y", "--lo", "0", "--hi", "20", "-s", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "histogram", "-f", "y,y", "--auto", "--nbins", "2", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "histogram", "-f", "y,y", "--lo", "0", "--hi", "20", "--nbins", "2", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "histogram", "-f", "", "--auto", "--nbins", "2", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "histogram", "-f", "nosuch", "--auto", "--nbins", "2", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "histogram", "-f", "y", "--auto", "--nbins", "2", "then", "put", "$n=NR.FILENAME", "shapes.csv", "in.csv")]
    [DataRow("sparkline", "--help")]
    [DataRow("help", "verb", "sparkline")]
    [DataRow("--icsv", "--ojson", "sparkline", "-f", "x,y,k,color,nosuch", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "sparkline", "-f", "y,y", "then", "put", "$n=NR.FILENAME", "shapes.csv", "in.csv")]
    [DataRow("--icsv", "--ojson", "sparkline", "-f", "", "shapes.csv")]
    [DataRow("--ijsonl", "--ojson", "sparkline", "-f", "a,b,c", "sparse.jsonl")]
    public async Task Run_Verb_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("bar")]
    [DataRow("bar", "-q")]
    [DataRow("bar", "-f")]
    [DataRow("bar", "-f", "a", "-c")]
    [DataRow("bar", "-f", "a", "-x")]
    [DataRow("bar", "-f", "a", "-b")]
    [DataRow("bar", "-f", "a", "-w", "1.5")]
    [DataRow("bar", "-f", "a", "--lo", "x")]
    [DataRow("bar", "-f", "a", "--hi", "x")]
    [DataRow("histogram")]
    [DataRow("histogram", "-q")]
    [DataRow("histogram", "-f")]
    [DataRow("histogram", "-f", "a", "-o")]
    [DataRow("histogram", "-f", "a")]
    [DataRow("histogram", "-f", "a", "--lo", "x")]
    [DataRow("histogram", "-f", "a", "--hi", "x")]
    [DataRow("histogram", "-f", "a", "--nbins", "x")]
    [DataRow("histogram", "-f", "a", "--auto", "--nbins", "0")]
    [DataRow("histogram", "-f", "a", "--auto", "--nbins", "-3")]
    [DataRow("histogram", "-f", "a", "--lo", "1", "--hi", "1")]
    [DataRow("--icsv", "--ojson", "histogram", "-f", "color", "--auto", "shapes.csv")]
    [DataRow("--icsv", "--ojson", "histogram", "-f", "color", "--lo", "0", "--hi", "1", "shapes.csv")]
    [DataRow("sparkline")]
    [DataRow("sparkline", "-q")]
    [DataRow("sparkline", "-f")]
    public async Task Run_BadFlagOrValue_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow(Mixed, "bar", "-f", "a", "--lo", "0", "--hi", "4", "-w", "8")]
    [DataRow(Mixed, "bar", "-f", "a", "--lo", "4", "--hi", "0", "-w", "8")]
    [DataRow(Mixed, "bar", "-f", "a", "--lo", "4", "--hi", "4", "-w", "8")]
    [DataRow(Mixed, "bar", "-f", "a", "--lo", "nan", "--hi", "4")]
    [DataRow(Mixed, "bar", "-f", "a", "--lo", "0", "--hi", "inf")]
    [DataRow(Mixed, "bar", "-f", "a,b,a", "--auto")]
    [DataRow(Mixed, "bar", "-f", "a,b,a", "-w", "3", "-c", "1", "-x", "2", "-b", "3", "then", "put", "$c=$a+1")]
    [DataRow("", "bar", "-f", "a", "--auto")]
    [DataRow("a=5\n", "bar", "-f", "a", "--auto")]
    [DataRow("a=1e7\na=0.00001\na=123456789\na=1e300\na=9223372036854775807\n", "bar", "-f", "a", "--auto")]
    [DataRow("a=100000\na=0.0001\n", "bar", "-f", "a", "--auto")]
    [DataRow("a=1000000\na=-0.0\n", "bar", "-f", "a", "--auto")]
    [DataRow(Mixed, "histogram", "-f", "a", "--lo", "0", "--hi", "4", "--nbins", "2")]
    [DataRow(Mixed, "histogram", "-f", "a", "--lo", "4", "--hi", "0", "--nbins", "2")]
    [DataRow(Mixed, "histogram", "-f", "a", "--lo", "nan", "--hi", "4", "--nbins", "2")]
    [DataRow(Mixed, "histogram", "-f", "a", "--lo", "0", "--hi", "inf", "--nbins", "2")]
    [DataRow("", "histogram", "-f", "a", "--auto", "--nbins", "3")]
    [DataRow("", "histogram", "-f", "a", "--auto", "-s")]
    [DataRow("a=5\n", "histogram", "-f", "a", "--auto", "--nbins", "3")]
    [DataRow("a=1e300\na=-1e300\na=1\n", "histogram", "-f", "a", "--auto", "--nbins", "3")]
    [DataRow(Mixed, "sparkline", "-f", "a,b,b,c")]
    [DataRow("", "sparkline", "-f", "a")]
    [DataRow("a=1e300\na=0x10\na=0.00001\n", "sparkline", "-f", "a")]
    public async Task Run_Values_MatchMlr(string input, params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, arguments)).ExitCode);

    [TestMethod]
    [DataRow("NR==1{$a=log(-1)}")]
    [DataRow("NR==2{$a=log(-1)}")]
    [DataRow("NR==2{$a=-log(0)}")]
    [DataRow("$a=-log(0)")]
    public async Task Run_FloatsThatAreNotFinite_MatchMlr(string assignment)
    {
        const string input = "a=1\na=2\na=3\n";
        foreach (string verb in new[] { "bar --auto", "bar --hi 4", "histogram --auto --nbins 2", "histogram --lo 0 --hi 3 --nbins 2", "sparkline" })
        {
            await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, ["put", assignment, "then", .. verb.Split(' '), "-f", "a"]);
        }
    }

    [TestMethod]
    [DataRow(0, "bar", "--auto", "-f", "a")]
    [DataRow(0, "bar", "-f", "a")]
    [DataRow(0, "sparkline", "-f", "a")]
    [DataRow(1, "histogram", "--auto", "-f", "a")]
    [DataRow(1, "histogram", "--lo", "0", "--hi", "8", "-f", "a")]
    public async Task Run_ValuesOfEveryType_MatchMlr(int expectedExitCode, params string[] verb) =>
        Assert.AreEqual(expectedExitCode, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, EveryType, ["--json", .. verb])).ExitCode);

    [TestMethod]
    [DataRow("histogram", "--auto", "-f", "a")]
    [DataRow("histogram", "--lo", "0", "--hi", "8", "-f", "a")]
    public async Task Run_NestedValue_StopsHistogramAsMlr(params string[] verb) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, """{"a":{"b":[1,{"c":2}],"d":{}}}""", ["--json", .. verb])).ExitCode);

    [TestMethod]
    [DataRow("a=1\n", "bar", "-f", "a", "-w", "0")]
    [DataRow("a=1\n", "bar", "-f", "a", "-w", "-1")]
    [DataRow("a=1\n", "bar", "-f", "a", "-w", "-5")]
    [DataRow("a=1\n", "bar", "-f", "a", "--lo")]
    [DataRow("a=1\n", "histogram", "-f", "a", "--nbins")]
    [DataRow("a=0\n", "histogram", "-f", "a", "--lo", "0", "--hi", "1e-320")]
    [DataRow("a=0.8999999999999999\n", "histogram", "-f", "a", "--lo", "0", "--hi", "0.9", "--nbins", "2")]
    [DataRow("a=1\na=2\n", "put", "NR==2{$a=log(0)}", "then", "histogram", "-f", "a", "--auto")]
    public async Task Run_WhereMlrPanics_PanicsAlike(string input, params string[] arguments) =>
        await MillerComparer.AssertPanicsAlikeAsync(TestContext, input, arguments);
}
