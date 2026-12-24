namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>tac</c>, <c>group-by</c>, <c>group-like</c>, <c>decimate</c>, <c>gap</c>, <c>grep</c>, <c>repeat</c>,
/// <c>skip-trivial-records</c> and <c>check</c> with the pinned mlr 6.24.0. <see cref="MillerSeqgenDifferentialTests"/> covers <c>seqgen</c>.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerRecordsVerbsDifferentialTests
{
    private const string EmptyNames = "a=1\n=1,b=2\n=3\n";

    private const string NestedRecords =
        "{\"m\":{},\"n\":\"\"}\n{\"m\":[]}\n{\"m\":{\"x\":1},\"n\":[1,\"p\"]}\n{}\n{\"m\":null}\n{\"m\":\"\"}\n{\"m\":{\"x\":1},\"n\":[{\"y\":[1,[2]]}]}\n";

    // Prints where each record says it was read, for a verb that hands records on later.
    private static readonly string[] ThenContext = ["then", "put", "$n=NR.\":\".FNR.\":\".FILENAME.\":\".FILENUM; end{print NR.FILENAME}"];

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("tac")]
    [DataRow("group-by")]
    [DataRow("group-like")]
    [DataRow("decimate")]
    [DataRow("gap")]
    [DataRow("grep")]
    [DataRow("repeat")]
    [DataRow("skip-trivial-records")]
    [DataRow("check")]
    public async Task Run_HelpAndUnknownFlag_MatchMlr(string verb)
    {
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, verb, "--help")).ExitCode);
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, verb, "-h")).ExitCode);
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, "help", "verb", verb)).ExitCode);
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, verb, "-q")).ExitCode);
    }

    [TestMethod]
    [DataRow("group-by")]
    [DataRow("grep")]
    [DataRow("grep", "-i")]
    [DataRow("grep", "(")]
    [DataRow("grep", "-i", "(")]
    [DataRow("grep", "[[:alpha:]")]
    [DataRow("grep", "(?=a)")]
    [DataRow("grep", "a**")]
    [DataRow("grep", "a{1001}")]
    [DataRow("grep", @"\1")]
    [DataRow("grep", "(", "then", "decimate", "-n", "0")]
    [DataRow("repeat")]
    [DataRow("repeat", "-f")]
    [DataRow("repeat", "-n", "x")]
    [DataRow("repeat", "-n", "1.5")]
    [DataRow("decimate", "-g")]
    [DataRow("decimate", "-n", "0")]
    [DataRow("decimate", "-n", "-1")]
    [DataRow("decimate", "-n", "x")]
    [DataRow("gap")]
    [DataRow("gap", "-g")]
    [DataRow("gap", "-n", "x")]
    [DataRow("gap", "-n", "0x0")]
    [DataRow("gap", "-n", "-1")]
    public async Task Run_MissingOrWrongValue_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("tac")]
    [DataRow("group-by", "color")]
    [DataRow("group-by", "color,shape")]
    [DataRow("group-by", "code")]
    [DataRow("group-by", "")]
    [DataRow("group-by", "nosuch")]
    [DataRow("group-like")]
    [DataRow("decimate", "-n", "2")]
    [DataRow("decimate", "-n", "2", "-b")]
    [DataRow("decimate", "-n", "2", "-e", "-b")]
    [DataRow("decimate", "-n", "2", "-g", "color")]
    [DataRow("decimate")]
    [DataRow("gap", "-n", "2")]
    [DataRow("gap", "-n", "-2")]
    [DataRow("gap", "-g", "color")]
    [DataRow("grep", "red")]
    [DataRow("grep", "-v", "red")]
    [DataRow("repeat", "-n", "2")]
    [DataRow("repeat", "-f", "k")]
    [DataRow("repeat", "-f", "y")]
    [DataRow("skip-trivial-records")]
    [DataRow("check")]
    public async Task Run_OverTwoFiles_PassesTheRecordsAndTheirContextsAsMlr(params string[] verb) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, ["--icsv", "--ojson", .. verb, .. ThenContext, "shapes.csv", "colors.csv"])).ExitCode);

    [TestMethod]
    [DataRow("--ojson", "-n", "2")]
    [DataRow("--ojson", "-g", "color")]
    [DataRow("--ojsonl", "-n", "2")]
    [DataRow("--ocsv", "-n", "2")]
    [DataRow("--ocsv", "-g", "color")]
    [DataRow("--ocsvlite", "-n", "2")]
    [DataRow("--otsv", "-n", "2")]
    [DataRow("--opprint", "-n", "2")]
    [DataRow("--opprint", "-g", "color")]
    [DataRow("--oxtab", "-n", "2")]
    [DataRow("--oxtab", "-g", "color,shape")]
    [DataRow("--odkvp", "-n", "2")]
    [DataRow("--odkvp", "-g", "color")]
    [DataRow("--odkvp", "-g", "")]
    [DataRow("--odkvp", "-n", "1", "-g", "shape")]
    [DataRow("--onidx", "-n", "2")]
    [DataRow("--omd", "-n", "2")]
    public async Task Run_Gap_MatchesMlrInEachFormat(string outputFlag, params string[] flags) =>
        await MillerComparer.AssertMatchesAsync(TestContext, ["--icsv", outputFlag, "gap", .. flags, "shapes.csv"]);

    [TestMethod]
    [DataRow("grep", "^color=red,shape=square,k=1,x=0.5,y=10$")]
    [DataRow("grep", "-a", "^red,square,1,0.5,10$")]
    [DataRow("grep", "-a", "color")]
    [DataRow("grep", "-i", "RED")]
    [DataRow("grep", "-i", "-v", "-a", "RED|circle")]
    [DataRow("grep", "\"red\"")]
    [DataRow("grep", "")]
    [DataRow("--ofs", ";", "--ops", ":", "grep", "color=red,shape")]
    public async Task Run_Grep_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, ["--icsv", .. arguments, "shapes.csv"])).ExitCode);

    [TestMethod]
    [DataRow("skip-trivial-records")]
    [DataRow("group-by", "m")]
    [DataRow("group-by", "n,m")]
    [DataRow("group-like")]
    [DataRow("tac")]
    [DataRow("gap", "-g", "m")]
    [DataRow("decimate", "-n", "2", "-g", "m")]
    [DataRow("repeat", "-n", "2")]
    [DataRow("grep", "-v", "zzz")]
    [DataRow("grep", "m=null")]
    [DataRow("grep", "m=$")]
    [DataRow("grep", "m=\\{\\}")]
    [DataRow("grep", "m=\\{\n  \"x\": 1\n\\},n=\\[1, \"p\"\\]$")]
    [DataRow("grep", "-a", "\\[\n +\\{\n +\"y\": \\[1, \\[2\\]\\]")]
    [DataRow("grep", "-a", "\"y\": \\[\n +1,\n +\\[2\\]\n +\\]")]
    public async Task Run_MapsAndArrays_MatchMlr(params string[] verb) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, NestedRecords, ["--json", .. verb])).ExitCode);

    [TestMethod]
    [DataRow("x=0x2\nx=2.0\nx=-1\nx=abc\nx=\nx=010\nx=1e0\nx=0b11\ny=3\n")]
    public async Task Run_RepeatByField_TakesTheIntsMlrTakes(string input) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, "repeat", "-f", "x")).ExitCode);

    [TestMethod]
    [DataRow("gap", "-n", "0")]
    [DataRow("cat", "then", "gap", "-n", "0", "then", "put", "end{print NR}")]
    [DataRow("--ojson", "gap", "-n", "0")]
    public async Task Run_GapOfZero_PanicsAsMlr(params string[] arguments) =>
        await MillerComparer.AssertPanicsAlikeAsync(TestContext, "a=1\na=2\na=3\n", arguments);

    [TestMethod]
    [DataRow("a=1\n", "gap", "-n", "0")]
    [DataRow("a=1\na=2\n", "gap", "-n", "0", "-g", "a")]
    [DataRow("a=1\na=2\n", "head", "-n", "1", "then", "gap", "-n", "0")]
    [DataRow("a=1\na=2\n", "nothing", "then", "gap", "-n", "0")]
    [DataRow("a=1\na=2\n", "-n", "gap", "-n", "0")]
    public async Task Run_GapOfZeroThatNeverDivides_MatchesMlr(string input, params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, arguments)).ExitCode);

    [TestMethod]
    [DataRow("check")]
    [DataRow("check", "then", "put", "end{print NR}")]
    [DataRow("tac", "then", "check")]
    public async Task Run_CheckOnAnEmptyName_WarnsAsMlr(params string[] arguments)
    {
        ProcessResult mlr = await MillerComparer.AssertMatchesWithInputAsync(TestContext, EmptyNames, arguments);

        Assert.AreEqual(0, mlr.ExitCode);
    }

    [TestMethod]
    public async Task Run_CheckOnRaggedCsv_FailsAsMlr() =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, "--icsv", "check", "rag.csv")).ExitCode);
}
