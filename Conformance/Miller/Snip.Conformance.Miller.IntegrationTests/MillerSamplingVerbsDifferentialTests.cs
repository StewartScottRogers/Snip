namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>bootstrap</c>, <c>sample</c> and <c>shuffle</c> with the pinned mlr 6.24.0. With <c>--seed</c> both programs
/// must choose the same records, and leave the random numbers in the same place for the verbs after them.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerSamplingVerbsDifferentialTests
{
    private const string FiveRecords = "x=1\nx=2\nx=3\nx=4\nx=5\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("bootstrap", "--help")]
    [DataRow("bootstrap", "-n", "3", "-h")]
    [DataRow("help", "verb", "bootstrap")]
    [DataRow("sample", "--help")]
    [DataRow("sample", "-h")]
    [DataRow("help", "verb", "sample")]
    [DataRow("shuffle", "--help")]
    [DataRow("shuffle", "-h")]
    [DataRow("help", "verb", "shuffle")]
    public async Task Run_Help_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("bootstrap")]
    [DataRow("bootstrap", "-n", "0")]
    [DataRow("bootstrap", "-n", "-1")]
    [DataRow("bootstrap", "-n", "-5")]
    [DataRow("bootstrap", "-n", "2")]
    [DataRow("bootstrap", "-n", "12")]
    [DataRow("bootstrap", "then", "put", "$y=urand(); $n=NR.\":\".FNR")]
    [DataRow("bootstrap", "then", "shuffle", "then", "sample", "-k", "3", "then", "put", "$y=urand()")]
    [DataRow("sample", "-k", "0")]
    [DataRow("sample", "-k", "0", "then", "put", "-q", "end{print urand()}")]
    [DataRow("sample", "-k", "2")]
    [DataRow("sample", "-k", "2", "-g", "")]
    [DataRow("sample", "-k", "2", "-g", "nosuch")]
    [DataRow("sample", "-k", "9")]
    [DataRow("sample", "-k", "2", "then", "put", "$y=urand(); $n=NR.\":\".FNR")]
    [DataRow("filter", "$x > 2", "then", "sample", "-k", "1")]
    [DataRow("shuffle")]
    [DataRow("shuffle", "then", "put", "$y=urand()")]
    [DataRow("shuffle", "then", "put", "$n=NR.\":\".FNR; end{print NR}")]
    [DataRow("put", "$y=urand()", "then", "shuffle")]
    public async Task Run_SeededOnFiveRecords_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, FiveRecords, ["--seed", "1", .. arguments])).ExitCode);

    [TestMethod]
    [DataRow("bootstrap")]
    [DataRow("bootstrap", "-n", "2500")]
    [DataRow("sample", "-k", "20")]
    [DataRow("sample", "-k", "20", "then", "put", "$y=urand()")]
    [DataRow("sample", "-k", "4", "-g", "a")]
    [DataRow("sample", "-g", "a,b", "-k", "2")]
    [DataRow("sample", "-g", "b", "-k", "2", "then", "put", "$y=urand()")]
    [DataRow("shuffle")]
    [DataRow("shuffle", "then", "put", "$y=urand()")]
    public async Task Run_SeededOnAThousandRecords_MatchesMlr(params string[] arguments)
    {
        string input = string.Concat(Enumerable.Range(1, 1000).Select(number => $"x={number},a={number % 7}{(number % 10 == 0 ? string.Empty : $",b={number * number % 11}")}\n"));

        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, ["--seed", "1", .. arguments])).ExitCode);
    }

    [TestMethod]
    [DataRow("bootstrap")]
    [DataRow("bootstrap", "-n", "0")]
    [DataRow("bootstrap", "-n", "-5")]
    [DataRow("sample", "-k", "2")]
    [DataRow("shuffle")]
    public async Task Run_NoRecords_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    public async Task Run_SampleByAMapOrAnArray_MatchesMlr()
    {
        const string Input = """
            {"m":{"a":1,"b":[1,{"c":2}]},"x":1}
            {"m":{"a":1,"b":[1,{"c":2}]},"x":2}
            {"m":[1,2],"x":3}
            {"m":{},"x":4}
            {"m":[1,2],"x":5}
            {"m":"","x":6}
            """;

        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, Input, "--json", "--seed", "1", "sample", "-k", "1", "-g", "m")).ExitCode);
    }

    [TestMethod]
    [DataRow("bootstrap", "-q")]
    [DataRow("bootstrap", "-n", "x")]
    [DataRow("bootstrap", "-n", "0x3")]
    [DataRow("sample")]
    [DataRow("sample", "-q")]
    [DataRow("sample", "-g")]
    [DataRow("sample", "-g", "x")]
    [DataRow("sample", "-k", "x")]
    [DataRow("sample", "-k", "-1")]
    [DataRow("shuffle", "-q")]
    [DataRow("shuffle", "-n", "3")]
    public async Task Run_BadFlag_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("", "bootstrap", "-n", DisplayName = "bootstrap -n without a value")]
    [DataRow("", "sample", "-k", DisplayName = "sample -k without a value")]
    [DataRow("", "bootstrap", "-n", "2", DisplayName = "bootstrap draws from no records")]
    [DataRow("", "--ojson", "bootstrap", "-n", "2", DisplayName = "bootstrap draws from no records, JSON output")]
    [DataRow(FiveRecords, "sample", "-k", "35184372088833", DisplayName = "sample makes a reservoir longer than Go can")]
    [DataRow("", "-n", "put", "end{emit {\"a\":1}}", "then", "sample", "-k", "0", DisplayName = "sample draws below an NR of 0")]
    public async Task Run_WhereMlrPanics_GivesItsFirstLineAndExitCode(string input, params string[] arguments) =>
        await MillerComparer.AssertPanicsAlikeAsync(TestContext, input, arguments);
}
