namespace Snip.Miller;

/// <summary>
/// <c>skip-trivial-records</c> makes the CSV and TSV readers pass over a line of empty fields that is not as long as the header, wherever the
/// verb is in the chain. Every expectation is measured from the pinned mlr 6.24.0.
/// </summary>
[TestClass]
public sealed class MillerTrivialInputLinesTests
{
    private const string Blank = "a,b\n1,2\n\n3,4\n";
    private const string BothRecords = "a=1,b=2\na=3,b=4\n";
    private const string Mismatch = "mlr: CSV header/data length mismatch 2 != 1 at filename blank.csv row 3\n";

    [TestMethod]
    [DataRow("skip-trivial-records")]
    [DataRow("cat", "then", "skip-trivial-records")]
    [DataRow("skip-trivial-records", "then", "cat")]
    [DataRow("skip-trivial-records", "then", "put", "$b = NR + 1 == 2 ? 2 : 4")]
    public void Run_VerbAnywhereInTheChain_PassesOverTheBlankLine(params string[] chain) =>
        Assert.AreEqual((0, BothRecords, string.Empty), Run(["--icsv", .. chain, "blank.csv"]));

    [TestMethod]
    public void Run_Tsv_PassesOverTheBlankLine() =>
        Assert.AreEqual((0, BothRecords, string.Empty), Run("--itsv", "cat", "then", "skip-trivial-records", "blank.tsv"));

    [TestMethod]
    public void Run_WithoutTheVerb_StopsAtTheBlankLine() =>
        Assert.AreEqual((1, "a=1,b=2\n", Mismatch), Run("--icsv", "cat", "blank.csv"));

    /// <summary>mlr copies its reader options for the left file as it builds the join, so only a verb before the join reaches it.</summary>
    [TestMethod]
    [DataRow("-u")]
    [DataRow("-s")]
    public void Run_JoinAfterTheVerb_PassesOverTheLeftFilesBlankLineToo(string order) =>
        Assert.AreEqual((0, BothRecords, string.Empty), Run("--icsv", "skip-trivial-records", "then", "join", order, "-j", "a", "-f", "blank.csv", "blank.csv"));

    [TestMethod]
    public void Run_JoinBeforeTheVerb_StopsAtTheLeftFilesBlankLine() =>
        Assert.AreEqual((1, string.Empty, Mismatch), Run("--icsv", "join", "-j", "a", "-f", "blank.csv", "then", "skip-trivial-records", "blank.csv"));

    [TestMethod]
    public void Run_InPlace_RewritesTheFileWithoutTheBlankLine()
    {
        FakeMillerSystem system = Files();

        Assert.AreEqual((0, string.Empty, string.Empty), FakeMillerSystem.RunWith(system, string.Empty, "-I", "--csv", "skip-trivial-records", "blank.csv"));

        Assert.AreEqual("a,b\n1,2\n3,4\n", system.Files.Files["blank.csv"]);
    }

    private static FakeMillerSystem Files()
    {
        FakeMillerSystem system = new();
        system.Files.Files["blank.csv"] = Blank;
        system.Files.Files["blank.tsv"] = Blank.Replace(',', '\t');
        return system;
    }

    private static (int ExitCode, string Output, string Error) Run(params string[] arguments) => FakeMillerSystem.RunWith(Files(), string.Empty, arguments);
}
