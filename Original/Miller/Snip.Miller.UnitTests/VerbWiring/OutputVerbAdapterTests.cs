using Snip.Cancellation;
using Snip.Command.Abstractions;
using Snip.Miller.Dsl.Functions;
using Snip.SideEffects;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// <c>tee</c> and <c>split</c> through <c>snip data</c>, with files and commands in memory, and refused over the real disk
/// and processes. Every expectation is measured from the pinned mlr 6.24.0.
/// </summary>
[TestClass]
public sealed class OutputVerbAdapterTests
{
    private const string BothAsJson = "[\n{\n  \"a\": 1,\n  \"b\": 2\n},\n{\n  \"a\": 3,\n  \"b\": 4\n}\n]\n";

    [TestMethod]
    public void Run_TeeWithItsOwnFormat_WritesTheRecordsAsTheyWereThere()
    {
        FakeMillerSystem system = new();

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "--csv", "tee", "--ojson", "x", "then", "put", "$a=9", "in.csv");

        Assert.AreEqual((0, "a,b\n9,2\n9,4\n", string.Empty), (exitCode, output, error));
        Assert.AreEqual(BothAsJson, system.Files.Files["x"]);
    }

    [TestMethod]
    public void Run_SplitIntoAFolder_NamesTheFilesByTheFormat()
    {
        FakeMillerSystem system = new();

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "--icsv", "--ojson", "split", "-n", "1", "--ocsv", "--folder", "f", "in.csv");

        Assert.AreEqual((0, string.Empty, string.Empty), (exitCode, output, error));
        CollectionAssert.AreEqual(new[] { "f" }, system.Files.Directories);
        Assert.AreEqual("a,b\n1,2\n", system.Files.Files[Path.Combine("f", "split_1.csv")]);
        Assert.AreEqual("a,b\n3,4\n", system.Files.Files[Path.Combine("f", "split_2.csv")]);
    }

    /// <summary>A map or array in a group field is named by its JSON text, as mlr's <c>String()</c> gives it.</summary>
    [TestMethod]
    [DataRow("{\"c\":{\"d\":3}}", "split_%7B%0A++%22d%22%3A+3%0A%7D.jsonl")]
    [DataRow("{\"c\":[1,2]}", "split_%5B1%2C+2%5D.jsonl")]
    [DataRow("{\"c\":{}}", "split_%7B%7D.jsonl")]
    [DataRow("{\"c\":1.500}", "split_1.500.jsonl")]
    [DataRow("{\"c\":true}", "split_true.jsonl")]
    public void Run_SplitByAnyKindOfValue_NamesTheFileByItsText(string record, string expected)
    {
        FakeMillerSystem system = new();

        Assert.AreEqual((0, string.Empty, string.Empty), FakeMillerSystem.RunWith(system, record + "\n", "--ijsonl", "--ojsonl", "split", "-g", "c"));

        Assert.Contains(expected, system.Files.Files.Keys);
    }

    [TestMethod]
    [DataRow(new[] { "tee", "--help" }, 0, "Usage: mlr tee ", "")]
    [DataRow(new[] { "help", "verb", "split" }, 0, "split\nUsage: mlr split ", "")]
    [DataRow(new[] { "tee", "-q", "x" }, 1, "", "mlr tee: option \"-q\" not recognized\n")]
    [DataRow(new[] { "split", "-n", "1", "--ofs" }, 1, "", "mlr: option \"--ofs\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.\n")]
    [DataRow(new[] { "split", "-n" }, 2, "", "panic: runtime error: index out of range [3] with length 3\n")]
    [DataRow(new[] { "tee", "nodir/x", "missing.csv" }, 1, "", "mlr: open nodir/x: The system cannot find the path specified.\n")]
    [DataRow(new[] { "--icsv", "split", "-n", "0", "in.csv" }, 2, "", "panic: runtime error: integer divide by zero\n")]
    public void Run_HelpOrError_EndsTheRun(string[] arguments, int expectedExitCode, string expectedOutputStart, string expectedError)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((expectedExitCode, expectedError), (exitCode, error));
        StringAssert.StartsWith(output, expectedOutputStart);
        Assert.AreEqual(expectedOutputStart.Length == 0, output.Length == 0);
    }

    /// <summary>mlr ends the verbs after the one that failed, so what they were given before it is written.</summary>
    [TestMethod]
    public void Run_SplitFailsOnTheSecondRecord_LaterVerbsStillEmitTheFirst()
    {
        FakeMillerSystem system = new();
        system.Files.Files["two.jsonl"] = "{\"a\":\"ok\"}\n{\"a\":\"nodir/x\"}\n{\"a\":\"never\"}\n";

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(
            system, string.Empty, "--ijsonl", "--ojsonl", "split", "-v", "-e", "--prefix", string.Empty, "-g", "a", "then", "tail", "then", "put", "end{emit {\"n\":NR}}", "two.jsonl");

        Assert.AreEqual((1, "{\"a\": \"ok\"}\n{\"n\": 2}\n", "mlr: open nodir/x.jsonl: The system cannot find the path specified.\n"), (exitCode, output, error));
    }

    [TestMethod]
    public void Run_LaterVerbFailsToo_ReportsTheFirstFailureOnly()
    {
        (int exitCode, _, string error) = FakeMillerSystem.Run(
            "--icsv", "--ojson", "split", "-v", "-n", "1", "--prefix", "nodir/p", "then", "put", "-q", "end{print asserting_int(\"x\")}", "in.csv");

        Assert.AreEqual((1, "mlr: open nodir/p_1.json: The system cannot find the path specified.\n"), (exitCode, error));
    }

    /// <summary>
    /// mlr mostly completes a file before the failure, and sometimes loses it (ADR-0255). Here it is always complete: also for the records
    /// after the failing one, whatever fails, and with the brackets of its format.
    /// </summary>
    [TestMethod]
    [DataRow(new[] { "--ojsonl", "tee", "--ojson", "x", "then", "split", "-n", "9", "--prefix", "nodir/p" }, "", "mlr: open nodir/p_1.jsonl: The system cannot find the path specified.\n", DisplayName = "split")]
    [DataRow(new[] { "--ojsonl", "tee", "--ojson", "x", "then", "put", "$c = asserting_string($a)" }, "", "mlr: is_string type-assertion failed at NR=1 FNR=1 FILENAME=in.csv\n", DisplayName = "assertion")]
    [DataRow(new[] { "--ojsonl", "tee", "--ojson", "x", "then", "cat", "then", "tee", "-o", "nosuch", "y", "then", "tee", "-o", "nosuch", "z" }, "", "mlr: error writing to tee \"> y\":\noutput file format \"nosuch\" not found\n", DisplayName = "tee")]
    [DataRow(new[] { "--ocsv", "tee", "--ojson", "x", "then", "put", "if (NR == 2) {unset $b; $c = 5; $d = 6}" }, "a,b\n1,2\n", "mlr: CSV schema change: first keys \"a,b\"; current keys \"a,c,d\"\nmlr: exiting due to data error\n", DisplayName = "the writer")]
    [DataRow(new[] { "--ojsonl", "tail", "then", "tee", "--ojson", "x", "then", "split", "-n", "9", "--prefix", "nodir/p" }, "", "mlr: open nodir/p_1.jsonl: The system cannot find the path specified.\n", DisplayName = "at the end of the stream")]
    public void Run_FailureAfterTee_StillCompletesItsFile(string[] arguments, string expectedOutput, string expectedError)
    {
        FakeMillerSystem system = new();

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, ["--icsv", .. arguments, "in.csv"]);

        Assert.AreEqual((1, expectedOutput, expectedError), (exitCode, output, error));
        Assert.AreEqual(BothAsJson, system.Files.Files["x"]);
    }

    [TestMethod]
    public void Run_FailureAfterTee_ReadsNoFurtherThanTheBatchOrTheFile()
    {
        FakeMillerSystem system = new();
        string[] failing = ["then", "put", "$c = asserting_string($i)"];

        FakeMillerSystem.RunWith(system, string.Empty, ["--igen", "--gen-stop", "9000000000000000000", "--ojsonl", "tee", "x", .. failing]);
        FakeMillerSystem.RunWith(system, string.Empty, ["--icsv", "--ojsonl", "tee", "y", .. failing, "in.csv", "in.csv"]);

        Assert.AreEqual(500, system.Files.Files["x"].Count(character => character == '\n'));
        Assert.AreEqual(2, system.Files.Files["y"].Count(character => character == '\n'));
    }

    /// <summary>The file does not take the second record: the records still go on to the end, and then the run fails (ADR-0255).</summary>
    [TestMethod]
    [DataRow(new[] { "tee", "x" }, "x", "mlr: error closing tee \"> x\":\nexiting due to data error\n")]
    [DataRow(new[] { "split", "-v", "-m", "1" }, "split_1.csv", "mlr: file-close error: exiting due to data error\n")]
    [DataRow(new[] { "split", "-v", "-n", "9" }, "split_1.csv", "mlr: exiting due to data error\n")]
    public void Run_FileCannotTakeARecord_KeepsTheOutputAndExitsOne(string[] verb, string file, string expectedError)
    {
        FakeMillerSystem system = new();

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(
            system, "{\"a\":1}\n{\"b\":2,\"c\":3}\n{\"a\":4}\n", ["--ijsonl", "--ojsonl", .. verb[..1], "--ocsv", .. verb[1..]]);

        Assert.AreEqual((1, "{\"a\": 1}\n{\"b\": 2, \"c\": 3}\n{\"a\": 4}\n"), (exitCode, output));
        Assert.AreEqual("mlr: CSV schema change: first keys \"a\"; current keys \"b,c\"\n" + expectedError, error);
        Assert.AreEqual("a\n1\n", system.Files.Files[file]);
    }

    /// <summary>Generated input stops early once <c>head</c> has enough, but never before the file has every record.</summary>
    [TestMethod]
    [DataRow(new[] { "tee", "x" }, "x")]
    [DataRow(new[] { "split", "-v", "-m", "1" }, "split_1.jsonl")]
    public void Run_BeforeHead_StillGetsEveryGeneratedRecord(string[] verb, string file)
    {
        FakeMillerSystem system = new();

        (int exitCode, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, ["--igen", "--gen-stop", "1700", "--ojsonl", .. verb, "then", "head", "-n", "1"]);

        Assert.AreEqual((0, "{\"i\": 1}\n"), (exitCode, output));
        Assert.AreEqual(1700, system.Files.Files[file].Count(character => character == '\n'));
    }

    [TestMethod]
    public void Run_AfterHead_DoesNotKeepTheInputGoing()
    {
        FakeMillerSystem system = new();

        (int exitCode, _, _) = FakeMillerSystem.RunWith(system, string.Empty, "--igen", "--gen-stop", "9000000000000000000", "--ojsonl", "head", "-n", "1", "then", "tee", "x");

        Assert.AreEqual((0, "{\"i\": 1}\n"), (exitCode, system.Files.Files["x"]));
    }

    /// <summary>Through the MCP server nothing is written and nothing runs (ADR-0213). DIR is a temporary directory; a command that ran would make DIR/ran.</summary>
    [TestMethod]
    [DataRow("tee", "DIR/x")]
    [DataRow("tee", "-a", "DIR/x")]
    [DataRow("tee", "-p", "echo ran > DIR/ran")]
    [DataRow("split", "-n", "1", "--prefix", "DIR/p")]
    [DataRow("split", "-m", "1", "--prefix", "DIR/p")]
    [DataRow("split", "-g", "a", "--prefix", "DIR/p")]
    [DataRow("split", "-n", "1", "--folder", "DIR/new")]
    [DataRow("split", "-n", "1", "--folder", "DIR/new/er")]
    [DataRow("split", "-n", "1", "--folder", "DIR")]
    [DataRow("put", "-q", "print | \"echo ran > DIR/ran\", 1")]
    [DataRow("put", "-q", "tee | \"echo ran > DIR/ran\", $*")]
    public void Run_WhileSideEffectsAreRefused_LeavesNothingBehind(params string[] verb)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-miller-refused-");
        try
        {
            string[] arguments = ["--icsv", "--ojson", .. verb.Select(argument => argument.Replace("DIR", directory.FullName.Replace('\\', '/'), StringComparison.Ordinal))];

            using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();
            (int exitCode, string error) = RunOnTheRealDisk(arguments);

            Assert.AreEqual(1, exitCode);
            StringAssert.Contains(error, "not allowed here");
            Assert.IsEmpty(directory.GetFileSystemInfos());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary><c>system</c> and <c>exec</c>: the refusal itself comes out, and the MCP server reports it.</summary>
    [TestMethod]
    public void Processes_WhileProgramsAreRefused_RunNothing()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-miller-refused-");
        try
        {
            string folder = directory.FullName.Replace('\\', '/');
            using CancellableCalls calls = new(CancellationToken.None);
            MillerProcesses processes = new(MillerRunEnvironment.CopyOfThisProcess(), File.OpenRead, calls);

            using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

            Assert.ThrowsExactly<SideEffectRefusedException>(() => processes.RunShellCommand($"echo ran > {folder}/ran"));
            Assert.ThrowsExactly<SideEffectRefusedException>(() => processes.RunProgram(new MillerProgramRequest("dotnet", ["new", "globaljson", "-o", folder], null, null, null, false)));
            Assert.IsEmpty(directory.GetFileSystemInfos());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static (int ExitCode, string Error) RunOnTheRealDisk(string[] arguments)
    {
        FakeMillerSystem fake = new();
        using CancellableCalls calls = new(CancellationToken.None);
        MillerSystem system = fake.System with { Files = new MillerDiskFiles(OperatingSystem.IsWindows()), Processes = new MillerProcesses(MillerRunEnvironment.CopyOfThisProcess(), File.OpenRead, calls) };
        using StringReader input = new(FakeMillerSystem.InCsv);
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = new MillerCommand(system).Run(new SnipInvocation(arguments, input, output, error, CancellationToken.None));
        return (exitCode, error.ToString());
    }
}
