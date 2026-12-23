namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>tee</c> and <c>split</c> with the pinned mlr 6.24.0, the files and folders they leave included. Both
/// programs run in a temporary directory, and no case names a path outside it.
/// </summary>
/// <remarks>
/// What mlr does when a file does not take every record varies from run to run (ADR-0255), so no case here does that.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerOutputVerbsDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("tee", "--help")]
    [DataRow("split", "-h")]
    [DataRow("help", "verb", "tee")]
    [DataRow("help", "verb", "split")]
    [DataRow("--icsv", "--ojson", "tee", "x.json", "in.csv")]
    [DataRow("--icsv", "--ojson", "tee", "x.json", "then", "put", "$c=1", "in.csv")]
    [DataRow("--icsv", "--opprint", "tee", "x.txt", "then", "put", "$a=\"changed\"", "shapes.csv")]
    [DataRow("--icsv", "--opprint", "tee", "--ojson", "x.json", "then", "put", "$c=1", "in.csv")]
    [DataRow("--icsv", "--ojson", "tee", "-o", "csv", "--ofs", ";", "x.csv", "in.csv")]
    [DataRow("--icsv", "--ojson", "tee", "--ojson", "x.json", "--icsv", "in.csv")]
    [DataRow("--csv", "tee", "-a", "gaps.csv", "in.csv")]
    [DataRow("--csv", "tee", "-a", "new.csv", "in.csv")]
    [DataRow("--csv", "tee", "-p", "-a", "new.csv", "in.csv")]
    [DataRow("--csv", "tee", "in.csv", "in.csv")]
    [DataRow("--icsv", "--ojson", "tee", "x", "then", "tee", "y", "then", "nothing", "in.csv")]
    [DataRow("--icsv", "--ojson", "filter", "false", "then", "tee", "x", "in.csv")]
    [DataRow("--ijsonl", "--ojson", "tee", "--oxtab", "x", "sparse.jsonl")]
    public async Task Run_Tee_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("--csv", "tee", "-p", "sort", "then", "nothing", "in.csv")]
    [DataRow("--csv", "tee", "-a", "-p", "sort", "then", "nothing", "in.csv")]
    [DataRow("--icsv", "--ojson", "tee", "-p", "--ocsv", "sort", "then", "nothing", "in.csv")]
    public async Task Run_TeeToACommand_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("-n", "2")]
    [DataRow("-m", "4")]
    [DataRow("-n", "-2")]
    [DataRow("-m", "-2")]
    [DataRow("-g", "color")]
    [DataRow("-g", "color,shape")]
    [DataRow("-g", "color,shape", "-j", "-")]
    [DataRow("-g", "y")]
    [DataRow("-g", "nosuch")]
    [DataRow("-g", "")]
    [DataRow("-g", "color", "--prefix", "p")]
    [DataRow("-g", "color", "--prefix", "")]
    [DataRow("-g", "color", "-j", "+", "--prefix", "p q")]
    [DataRow("-n", "2", "--prefix", "", "-j", "-")]
    [DataRow("-n", "2", "--suffix", "dat")]
    [DataRow("-n", "2", "--folder", "new")]
    [DataRow("-n", "2", "--folder", "new/a/../b/")]
    [DataRow("-n", "2", "--folder", ".")]
    [DataRow("-n", "2", "--folder", "")]
    [DataRow("-g", "color", "--folder", "new", "--prefix", "../p")]
    [DataRow("-n", "2", "-v")]
    [DataRow("-g", "color", "-v")]
    [DataRow("-m", "2", "-v")]
    [DataRow("-g", "color", "-e")]
    [DataRow("-n", "2", "--ojson")]
    [DataRow("-n", "2", "--ojsonl")]
    [DataRow("-g", "shape", "-o", "tsv")]
    [DataRow("-m", "2", "--oxtab")]
    [DataRow("-m", "2", "--c2p")]
    public async Task Run_Split_MatchesMlr(params string[] flags) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(TestContext, ["--csv", "split", .. flags, "shapes.csv"])).ExitCode);

    [TestMethod]
    [DataRow("--csv", "tee", "shapes.csv", "then", "split", "-n", "1", "--suffix", "csv", "in.csv")]
    [DataRow("--csv", "split", "-n", "1", "-a", "then", "put", "-q", "tee > \"split_1.csv\", $*", "in.csv")]
    [DataRow("--csv", "tee", "split_a.csv", "then", "put", "$a=\"a\"", "then", "split", "-a", "-g", "a", "--prefix", "gaps", "-j", "", "in.csv")]
    [DataRow("--icsv", "--ojson", "split", "-n", "1", "-v", "then", "put", "$a=\"changed\"", "in.csv")]
    [DataRow("--icsv", "--ojson", "split", "-n", "1", "then", "put", "end{print NR}", "in.csv")]
    [DataRow("--ijsonl", "--ocsv", "split", "-g", "a", "sparse.jsonl")]
    [DataRow("--ijsonl", "--ojson", "split", "-g", "c", "sparse.jsonl")]
    [DataRow("-n", "--ojson", "split", "-n", "1", "--folder", "new")]
    public async Task Run_SplitInAChain_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(TestContext, arguments)).ExitCode);

    /// <summary>A value from the data cannot choose the folder: its separators are escaped.</summary>
    [TestMethod]
    [DataRow("../../x/y z")]
    [DataRow("..")]
    [DataRow("C:\\x")]
    [DataRow("a?b*c%2F\u00e9~|")]
    public async Task Run_SplitByAValueWithSeparators_WritesTheEscapedNameAsMlr(string value) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(
            TestContext, "--icsv", "--ojson", "put", "-S", $"$a=\"{value.Replace("\\", "\\\\", StringComparison.Ordinal)}\"", "then", "split", "-g", "a", "in.csv")).ExitCode);

    /// <summary>The second record fails; the verbs after <c>split</c> still end, and emit what the first left with them.</summary>
    [TestMethod]
    public async Task Run_SplitFailsPartWay_LaterVerbsEndAsInMlr() =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(
            TestContext, "--icsv", "--ojson", "put", "$a = NR == 1 ? \"ok\" : \"nodir/x\"", "then", "split", "-v", "-e", "--prefix", "", "-g", "a", "then", "tail", "then", "put", "end{emit {\"n\":NR}}", "in.csv")).ExitCode);

    /// <summary>
    /// A verb that fails after <c>tee</c> does not cost its file a record of the batch. When the writer fails, mlr varies (ADR-0255).
    /// </summary>
    [TestMethod]
    [DataRow("--icsv", "--ojsonl", "tee", "--ojson", "x", "then", "split", "-n", "1", "--prefix", "nodir/p", "in.csv")]
    [DataRow("--icsv", "--ojsonl", "tee", "--ojson", "x", "then", "tail", "then", "split", "-n", "1", "--prefix", "nodir/p", "in.csv")]
    [DataRow("--icsv", "--ojsonl", "split", "-v", "-n", "1", "then", "put", "$c = asserting_string($a)", "in.csv")]
    [DataRow("--icsv", "--ojsonl", "tee", "x", "then", "put", "if (NR == 1) {int x = \"a\"}", "in.csv")]
    public async Task Run_FailureAfterTeeOrSplit_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(TestContext, arguments)).ExitCode);

    /// <summary><c>-e</c> lets a value name a folder; these stay inside the temporary directory.</summary>
    [TestMethod]
    [DataRow("new/y z", 0)]
    [DataRow("new/../y", 0)]
    [DataRow("nodir/y", 1)]
    public async Task Run_SplitUnescaped_MatchesMlr(string value, int expectedExitCode) =>
        Assert.AreEqual(expectedExitCode, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(
            TestContext, "--csv", "split", "-v", "-n", "9", "--folder", "new", "then", "put", $"$a=\"{value}\"", "then", "split", "-e", "--prefix", "", "-g", "a", "in.csv")).ExitCode);

    [TestMethod]
    public async Task Run_SplitOnThreeThousandValues_WritesThreeThousandFilesAsMlr() =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(TestContext, "--ocsv", "seqgen", "--stop", "3000", "then", "split", "-g", "i")).ExitCode);

    /// <summary>mlr keeps 256 files open; one it closed and opens again to append gets its header, or its brackets, again.</summary>
    [TestMethod]
    [DataRow("--ocsv", "$g=$i%256")]
    [DataRow("--ocsv", "$g=$i%257")]
    [DataRow("--ojson", "$g=$i%7==0?0:$i%400")]
    public async Task Run_SplitOverMoreFilesThanStayOpen_MatchesMlr(string format, string grouping) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(
            TestContext, format, "seqgen", "--stop", "1200", "then", "put", grouping, "then", "split", "-g", "g")).ExitCode);

    /// <summary><c>head</c> after <c>tee</c> does not keep records from the file. After <c>split</c> mlr stops early at a point that varies, so there it is compared below one batch.</summary>
    [TestMethod]
    [DataRow("--igen", "--gen-stop", "3000", "--ojson", "tee", "x", "then", "head", "-n", "1")]
    [DataRow("seqgen", "--stop", "3000", "then", "tee", "x", "then", "head", "-n", "1")]
    [DataRow("--icsv", "--ojson", "head", "-n", "1", "then", "tee", "x", "in.csv")]
    [DataRow("--csv", "split", "-v", "-g", "color", "then", "head", "-n", "1", "shapes.csv")]
    public async Task Run_BeforeHead_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("--csv", "tee")]
    [DataRow("--csv", "tee", "-p")]
    [DataRow("--csv", "tee", "-q", "x", "in.csv")]
    [DataRow("--csv", "tee", "--ofs")]
    [DataRow("--csv", "tee", "-o")]
    [DataRow("--csv", "tee", "nodir/x.csv", "in.csv")]
    [DataRow("--csv", "tee", ".", "in.csv")]
    [DataRow("--csv", "tee", "", "in.csv")]
    [DataRow("--csv", "tee", "x", "nosuch.csv")]
    [DataRow("--csv", "tee", "then", "cat", "in.csv")]
    [DataRow("--csv", "tee", "x", "then", "put", "$x=", "in.csv")]
    [DataRow("--icsv", "--ojson", "tee", "-o", "nosuch", "x", "in.csv")]
    [DataRow("--csv", "--no-shell", "tee", "-p", "sort", "in.csv")]
    [DataRow("--csv", "tee", "--no-shell", "-p", "sort", "in.csv")]
    [DataRow("--csv", "split", "in.csv")]
    [DataRow("--csv", "split", "-n", "1", "-m", "1", "in.csv")]
    [DataRow("--csv", "split", "-n", "1", "-g", "", "in.csv")]
    [DataRow("--csv", "split", "-q", "in.csv")]
    [DataRow("--csv", "split", "-n", "x", "in.csv")]
    [DataRow("--csv", "split", "-g")]
    [DataRow("--csv", "split", "--prefix")]
    [DataRow("--csv", "split", "--suffix")]
    [DataRow("--csv", "split", "--folder")]
    [DataRow("--csv", "split", "-j")]
    [DataRow("--csv", "split", "-o")]
    [DataRow("--icsv", "--ojson", "split", "-n", "1", "-o", "nosuch", "in.csv")]
    [DataRow("--icsv", "--ojson", "split", "-v", "-n", "1", "--prefix", "nodir/p", "then", "put", "end{print 3}", "in.csv")]
    [DataRow("--csv", "split", "-n", "1", "--folder", "in.csv", "in.csv")]
    [DataRow("--csv", "split", "-n", "1", "--folder", "in.csv/new", "in.csv")]
    [DataRow("--csv", "split", "-n", "1", "--folder", "new", "nosuch.csv")]
    [DataRow("--csv", "split", "-n", "1", "--folder", "new", "--prefix", "nodir/p", "in.csv")]
    public async Task Run_Refused_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("--csv", "tee", "a?b", "in.csv")]
    [DataRow("--csv", "split", "-n", "1", "--folder", "a?b/c", "in.csv")]
    public async Task Run_NameWindowsForbids_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(TestContext, arguments)).ExitCode);
}
