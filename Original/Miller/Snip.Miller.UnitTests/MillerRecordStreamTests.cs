namespace Snip.Miller;

/// <summary>
/// The record stream's inputs, contexts, batches and error policy, through <see cref="MillerCommand"/>; every
/// expectation measured from the pinned mlr 6.24.0.
/// </summary>
[TestClass]
public sealed class MillerRecordStreamTests
{
    private const string BothRecords = "[\n{\n  \"a\": 1,\n  \"b\": 2\n},\n{\n  \"a\": 3,\n  \"b\": 4\n}\n]\n";

    [TestMethod]
    public void Run_DslStatementError_KeepsTheOutputAndEndsTheWriter()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--icsv", "--ojson", "put", "print \"p\"; if (NR==2) {int x = \"a\"}", "in.csv");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("p\n[\n{\n  \"a\": 1,\n  \"b\": 2\n}p\n\n]\n", output);
        Assert.AreEqual("mlr: couldn't assign variable int x from value string a\n", error);
    }

    [TestMethod]
    [DataRow(new[] { "--icsv", "--ojson", "put", "print \"x\"; $c = asserting_int(\"q\")", "in.csv" }, "mlr: is_int type-assertion failed at NR=1 FNR=1 FILENAME=in.csv\n", DisplayName = "assertion")]
    [DataRow(new[] { "--icsv", "--ojson", "filter", "$a", "in.csv" }, "mlr: filter expression did not evaluate to boolean: got 1 value int\n", DisplayName = "filter not boolean")]
    [DataRow(new[] { "--icsv", "--ojson", "put", "if (NR==2) {$a=\"x\"}", "then", "stats2", "-a", "linreg-ols", "-f", "a,b", "in.csv" }, "mlr: couldn't parse \"x\" as number.", DisplayName = "verb runtime error")]
    public void Run_FatalError_LosesTheOutput(string[] arguments, string expectedError)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((1, string.Empty, expectedError), (exitCode, output, error));
    }

    /// <summary>mlr 6.24.0 does not finish this text in any useful time; .NET has no string so long (ADR-0265).</summary>
    [TestMethod]
    public void Run_NestedValueWhoseTextIsTooLong_StopsWithAMessage()
    {
        FakeMillerSystem system = new();
        system.Files.Files["deep.json"] = "{\"a\": " + new string('[', 100_000) + new string(']', 100_000) + "}\n";

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "--ijson", "--ojsonl", "nest", "--ivar", ";", "-f", "a", "deep.json");

        Assert.AreEqual((1, string.Empty, "mlr: a deeply nested value's JSON text would be 20000000000 characters, which is too long.\n"), (exitCode, output, error));
    }

    [TestMethod]
    public void Run_FatalErrorAfterMoreOutputThanMayBeHeld_KeepsWhatWasWritten()
    {
        FakeMillerSystem system = new();
        system.Files.Files["long.csv"] = "a\n" + new string('x', 1024 * 1024) + "\n2\n";

        (int exitCode, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, "--icsv", "--ojson", "repeat", "-n", "20", "then", "put", "if (NR==2) {$c = asserting_int(\"q\")}", "long.csv");

        Assert.AreEqual(1, exitCode);
        Assert.IsGreaterThanOrEqualTo(MillerOutput.LargestHeldLength, output.Length);
    }

    [TestMethod]
    public void Run_CsvSchemaChange_KeepsTheEarlierOutput()
    {
        FakeMillerSystem system = new();
        system.Files.Files["swap.csv"] = "b,a\n9,8\n";

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "--icsv", "--ocsv", "cat", "in.csv", "swap.csv");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("a,b\n1,2\n3,4\n", output);
        Assert.AreEqual("mlr: CSV schema change: first keys \"a,b\"; current keys \"b,a\"\nmlr: exiting due to data error\n", error);
    }

    [TestMethod]
    public void Run_MissingFileBeforeAGoodOne_ReadsTheRestAndReportsItLast()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--icsv", "--ojson", "cat", "missing.csv", "in.csv");

        Assert.AreEqual((1, BothRecords), (exitCode, output));
        Assert.AreEqual("mlr: open missing.csv: The system cannot find the file specified.\n", error);
    }

    [TestMethod]
    public void Run_MalformedFileBetweenGoodOnes_StopsThatFileOnly()
    {
        FakeMillerSystem system = new();
        system.Files.Files["rag.csv"] = "a,b\n1,2,3\n";
        system.Files.Files["in2.csv"] = "a,b\n1,2\n";

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "--icsv", "--ojson", "cat", "in.csv", "rag.csv", "in2.csv");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("[\n{\n  \"a\": 1,\n  \"b\": 2\n},\n{\n  \"a\": 3,\n  \"b\": 4\n},\n{\n  \"a\": 1,\n  \"b\": 2\n}\n]\n", output);
        Assert.AreEqual("mlr: CSV header/data length mismatch 2 != 3 at filename rag.csv row 2\n", error);
    }

    [TestMethod]
    public void Run_EndBlock_SeesTheLastFilesContext()
    {
        FakeMillerSystem system = new();
        system.Files.Files["in2.csv"] = "a,b\n1,2\n";

        (int exitCode, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, "--icsv", "--ojson", "put", "-q", "end{print NR.FNR.FILENAME.FILENUM}", "in.csv", "in2.csv");

        Assert.AreEqual((0, "31in2.csv2\n"), (exitCode, output));
    }

    [TestMethod]
    [DataRow("-n", "00(stdin)0\n", DisplayName = "no input")]
    [DataRow("--icsv", "00(stdin)1\n", DisplayName = "empty standard input")]
    public void Run_EndBlockWithoutFiles_SeesStandardInputsContext(string flag, string expected)
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run(flag, "put", "-q", "end{print NR.FNR.FILENAME.FILENUM}");

        Assert.AreEqual((0, expected), (exitCode, output));
    }

    [TestMethod]
    public void Run_NoFileNamed_ReadsStandardInput()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(new FakeMillerSystem(), FakeMillerSystem.InCsv, "--icsv", "--ojson", "cat");

        Assert.AreEqual((0, BothRecords, string.Empty), (exitCode, output, error));
    }

    [TestMethod]
    public void Run_RecordsPerBatchOne_WritesEachRecordWithItsPrintOutput()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("--icsv", "--ojson", "--records-per-batch", "1", "put", "print NR", "in.csv");

        Assert.AreEqual((0, "1\n[\n{\n  \"a\": 1,\n  \"b\": 2\n}2\n,\n{\n  \"a\": 3,\n  \"b\": 4\n}\n]\n"), (exitCode, output));
    }

    [TestMethod]
    public void Run_EndBlockEmit_FollowsTheRecords()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("--icsv", "--ojson", "put", "begin{@c=0} @c += 1; end{emit @c}", "in.csv");

        Assert.AreEqual((0, "[\n{\n  \"a\": 1,\n  \"b\": 2\n},\n{\n  \"a\": 3,\n  \"b\": 4\n},\n{\n  \"c\": 2\n}\n]\n"), (exitCode, output));
    }

    [TestMethod]
    public void Run_ChainOfThreeVerbs_SendsEachRecordThroughEveryVerb()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("--icsv", "--ojson", "head", "-n", "1", "then", "put", "$y = $a . \"x\"", "then", "sort", "-nr", "a", "in.csv");

        Assert.AreEqual((0, "[\n{\n  \"a\": 1,\n  \"b\": 2,\n  \"y\": \"1x\"\n}\n]\n"), (exitCode, output));
    }

    [TestMethod]
    [DataRow(new[] { "--igen", "--gen-stop", "2", "cat", "missing.csv" }, DisplayName = "a missing file is not opened")]
    [DataRow(new[] { "-n", "--igen", "--gen-stop", "2", "cat" }, DisplayName = "-n still generates")]
    public void Run_GenInput_GeneratesWithoutReadingAnyInput(string[] arguments)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(new FakeMillerSystem(), "i=7\n", arguments);

        Assert.AreEqual((0, "i=1\ni=2\n", string.Empty), (exitCode, output, error));
    }

    [TestMethod]
    public void Run_GenInput_GivesTheGeneratorsContext()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("--gen-stop", "2", "put", "-q", "end{print NR.\":\".FNR.\":\".FILENAME.\":\".FILENUM}");

        Assert.AreEqual((0, "2:2:(gen-pseudo-reader):1\n"), (exitCode, output));
    }

    [TestMethod]
    public void Run_GenValueThatIsNoNumber_StillRunsTheEndBlock()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--gen-stop", "x", "put", "-q", "end{print FILENAME.NR.FILENUM}");

        Assert.AreEqual((1, "(gen-pseudo-reader)01\n", "mlr: gen: stop \"x\" is not parseable as number\n"), (exitCode, output, error));
    }

    [TestMethod]
    [Timeout(60_000)]
    [DataRow(new[] { "head", "-n", "2" }, DisplayName = "head alone")]
    [DataRow(new[] { "cat", "then", "head", "-n", "2", "then", "cat" }, DisplayName = "head within the chain")]
    [DataRow(new[] { "--records-per-batch", "1", "head", "-n", "2" }, DisplayName = "batches of one")]
    public void Run_GenStepZeroIntoHead_Ends(string[] rest)
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run(["--igen", "--gen-step", "0", "--gen-stop", "3", .. rest]);

        Assert.AreEqual((0, "i=1\ni=1\n"), (exitCode, output));
    }

    /// <summary>Measured: mlr reads such files of up to 5,000 records to their end after <c>head</c> has its records; <see cref="MillerEarlyStopTests"/> has the longer ones.</summary>
    [TestMethod]
    public void Run_FileInputIntoHead_IsReadToItsEnd()
    {
        string input = string.Concat(Enumerable.Repeat("x=1\n", 1200));

        (_, string output, _) = FakeMillerSystem.RunWith(new FakeMillerSystem(), input, "head", "-n", "1", "then", "put", "-q", "end{print NR}");

        Assert.AreEqual("1200\n", output);
    }
}
