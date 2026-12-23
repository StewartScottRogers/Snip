namespace Snip.Conformance.Miller;

/// <summary>Compares <c>bootstrap-ci</c> with the pinned mlr 6.24.0: with <c>--seed</c> both programs must draw the same resamples and print the same digits.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerBootstrapCiDifferentialTests
{
    private const string FiveRecords = "x=1\nx=2\nx=3\nx=4\nx=5\n";

    private const string EveryStatistic =
        "count,null_count,distinct_count,mode,antimode,sum,mean,mad,var,stddev,meaneb,skewness,kurtosis,min,max,minlen,maxlen,median,p10,p99.9";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("bootstrap-ci", "--help")]
    [DataRow("bootstrap-ci", "-f", "x", "-h")]
    [DataRow("help", "verb", "bootstrap-ci")]
    public async Task Run_Help_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("-f", "x")]
    [DataRow("-f", "x,x", "-a", "mean,mean")]
    [DataRow("-f", "x", "-a", EveryStatistic)]
    [DataRow("-f", "x", "-a", EveryStatistic, "-i")]
    [DataRow("-f", "x", "-a", "")]
    [DataRow("-f", "x", "-n", "1")]
    [DataRow("-f", "x", "-c", "0.5")]
    [DataRow("-f", "x", "-c", "1e-9")]
    [DataRow("-f", "x", "-c", "0.9999999999999999")]
    [DataRow("-f", "x", "-c", "nan")]
    [DataRow("-f", "nosuch")]
    [DataRow("-f", "nosuch", "-n", "9223372036854775807")]
    [DataRow("-f", "x", "then", "put", "$y=urand(); $n=NR.\":\".FNR")]
    public async Task Run_SeededOnFiveRecords_MatchesMlr(params string[] flags) => await AssertSeededAsync(FiveRecords, flags);

    [TestMethod]
    [DataRow("x=a\nx=\nx=3\nx=abc\nx=-7.25\n", "-f", "x", "-a", EveryStatistic, DisplayName = "empty values and text")]
    [DataRow("x=a\nx=\nx=3\nx=abc\n", "-i", "-f", "x", "-a", EveryStatistic, DisplayName = "empty values and text, interpolated")]
    [DataRow("x=7\n", "-f", "x", "-a", EveryStatistic, DisplayName = "one value")]
    [DataRow("x=1\nx=1.0\nx=0x1\nx=1.00\nx=2\n", "-f", "x", "-a", EveryStatistic, DisplayName = "equal numbers written differently")]
    [DataRow("x=0.1\nx=0x1F\nx=1e3\nx=9223372036854775807\nx=5\n", "-f", "x", "-a", EveryStatistic, DisplayName = "large and hexadecimal numbers")]
    [DataRow("x=1\nx=\ny=3\n", "-f", "y,x", DisplayName = "fields in the order first seen")]
    [DataRow("x=1\nx=\n", "-f", "x", "-g", "x", DisplayName = "grouped by an empty value")]
    [DataRow("x=1,x_mean=7\nx_mean=5\nx=4,x_mean=3\n", "-f", "x,x_mean", "-g", "x_mean", DisplayName = "an output field over a group-by field")]
    [DataRow("x=1,g=7\nx=4,g=7\nx=5\ng=3\n", "-f", "x,g,x", "-g", "g,g", "-n", "10", DisplayName = "names given twice")]
    [DataRow("", "-f", "x", DisplayName = "no records")]
    public async Task Run_SeededOnUnevenRecords_MatchesMlr(string input, params string[] flags) => await AssertSeededAsync(input, flags);

    [TestMethod]
    [DataRow("-a", "mean,median,p10,var", "-f", "x,y", "-g", "shape", "-n", "200", "-c", "0.9")]
    [DataRow("-a", "mean,median,p10,var", "-f", "x,y", "-g", "shape", "-n", "200", "-c", "0.9", "-i")]
    [DataRow("-a", "skewness,mode,antimode,distinct_count", "-f", "y,x", "-g", "shape", "-n", "200")]
    public async Task Run_SeededOnShapes_MatchesMlr(params string[] flags)
    {
        string input = string.Concat(Enumerable.Range(1, 300).Select(number =>
            $"shape={(number % 3 == 0 ? "circle" : "square")}{(number % 7 == 0 ? string.Empty : $",x={number * 37 % 113}")},y={number * number % 101}.5\n"));

        await AssertSeededAsync(input, flags);
    }

    [TestMethod]
    public async Task Run_MapsAndArrays_MatchesMlr()
    {
        const string Input = """
            {"x":[1,2],"g":{"a":1}}
            {"x":{"b":3},"g":{"a":1}}
            {"x":[],"g":{"a":1}}
            {"x":[[[{"c":[]}]]],"g":{"a":2}}
            {"x":5,"g":{"a":1}}
            {"x":null,"g":{"a":1}}
            {"x":true,"g":{"a":1}}
            """;

        await MillerComparer.AssertMatchesWithInputAsync(
            TestContext, Input, "--json", "--seed", "1", "bootstrap-ci", "-f", "x", "-g", "g", "-a", "mean,mode,antimode,p50,min,max,distinct_count,minlen,null_count,count,sum");
    }

    [TestMethod]
    [DataRow]
    [DataRow("-q")]
    [DataRow("-f")]
    [DataRow("-f", "x", "-a")]
    [DataRow("-f", "x", "-g")]
    [DataRow("-f", "x", "-a", "nosuch")]
    [DataRow("-f", "x", "-a", "first")]
    [DataRow("-f", "x", "-a", "last")]
    [DataRow("-f", "x", "-n", "0")]
    [DataRow("-f", "x", "-n", "-5")]
    [DataRow("-f", "x", "-n", "x")]
    [DataRow("-f", "x", "-n", "99999999999999999999")]
    [DataRow("-f", "x", "-c", "0")]
    [DataRow("-f", "x", "-c", "1")]
    [DataRow("-f", "x", "-c", "-0.00001")]
    [DataRow("-f", "x", "-c", "1234567.25")]
    [DataRow("-f", "x", "-c", "1e30")]
    [DataRow("-f", "x", "-c", "inf")]
    [DataRow("-f", "x", "-c", "-inf")]
    [DataRow("-f", "x", "-c", "x")]
    public async Task Run_BadFlag_MatchesMlr(params string[] flags) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, ["bootstrap-ci", .. flags])).ExitCode);

    [TestMethod]
    [DataRow("-f", "x", "-n")]
    [DataRow("-f", "x", "-c")]
    [DataRow("-f", "x", "-i", "-c", "nan")]
    public async Task Run_WhereMlrPanics_GivesItsFirstLineAndExitCode(params string[] flags) =>
        await MillerComparer.AssertPanicsAlikeAsync(TestContext, FiveRecords, ["bootstrap-ci", .. flags]);

    /// <summary>The percentiles of <c>stats1</c> sort with Go's sort too, which past twelve values does not keep ties in the order they came.</summary>
    [TestMethod]
    [DataRow(13)]
    [DataRow(100)]
    [DataRow(120)]
    public async Task Run_Stats1PercentilesOfTiedValues_MatchesMlr(int count)
    {
        string[] tied = ["1", "1.0", "1.00", "2"];
        string input = string.Concat(Enumerable.Range(0, count).Select(index => $"x={tied[index % tied.Length]}\n"));

        await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, "stats1", "-a", "p25,median,p75", "-f", "x");
    }

    private async Task AssertSeededAsync(string input, string[] flags) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, ["--seed", "1", "bootstrap-ci", .. flags])).ExitCode);
}
