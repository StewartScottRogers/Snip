using Snip.Command.Abstractions;
using Snip.StandardStreams;

namespace Snip.Miller;

/// <summary>
/// Miller.md's Runs and Errors rows through <see cref="MillerCommand"/>, on in-memory files; every expectation was
/// measured from the pinned mlr 6.24.0 (Windows x64) with <c>in.csv</c> holding <c>a,b</c>, <c>1,2</c>, <c>3,4</c>.
/// </summary>
[TestClass]
public sealed class MillerCommandTests
{
    private const string JsonOut = "[\n{\n  \"a\": 1,\n  \"b\": 2\n},\n{\n  \"a\": 3,\n  \"b\": 4\n}\n]\n";

    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        MillerCommand command = new();

        Assert.AreEqual("data", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("Miller", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/johnkerl/miller"), command.Upstream.Repository);
        Assert.IsTrue(command.IsPorted);
        StringAssert.StartsWith(command.AiHelp, "## snip data (Miller 6.24.0)");
    }

    [TestMethod]
    public void Run_NullInvocation_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new MillerCommand().Run(null!));
    }

    [TestMethod]
    [DataRow(new[] { "--icsv", "--ojson", "cat", "in.csv" }, JsonOut, DisplayName = "--icsv --ojson cat")]
    [DataRow(new[] { "--icsv", "cat", "in.csv" }, "a=1,b=2\na=3,b=4\n", DisplayName = "--icsv cat")]
    [DataRow(new[] { "--icsv", "--opprint", "head", "-n", "1", "then", "put", "$c=$a+$b", "in.csv" }, "a b c\n1 2 3\n", DisplayName = "head then put")]
    [DataRow(new[] { "--c2p", "cat", "in.csv" }, "a b\n1 2\n3 4\n", DisplayName = "--c2p cat")]
    [DataRow(new[] { "--icsv", "--ojson", "filter", "$a==99", "in.csv" }, "", DisplayName = "filter passes none")]
    [DataRow(new[] { "--icsv", "filter", "-x", "$a==1", "in.csv" }, "a=3,b=4\n", DisplayName = "filter -x")]
    [DataRow(new[] { "--icsv", "nothing", "in.csv" }, "", DisplayName = "nothing")]
    [DataRow(new[] { "--icsv", "put", "stop", "in.csv" }, "a=1,b=2\na=3,b=4\n", DisplayName = "put stop")]
    [DataRow(new[] { "-n", "put", "end{print 1/0}" }, "+Inf\n", DisplayName = "-n put end")]
    [DataRow(new[] { "--icsv", "--ifs", ";", "--ojson", "cat", "in.csv" }, "[\n{\n  \"a,b\": \"1,2\"\n},\n{\n  \"a,b\": \"3,4\"\n}\n]\n", DisplayName = "--ifs ;")]
    [DataRow(new[] { "--version" }, "mlr 6.24.0\n", DisplayName = "--version")]
    [DataRow(new[] { "--bare-version" }, "6.24.0\n", DisplayName = "--bare-version")]
    [DataRow(new[] { "version" }, "mlr version 6.24.0 for windows/amd64/go1.26.10\n", DisplayName = "version")]
    [DataRow(new[] { "help", "verb" }, "mlr help verb takes at least one required argument.\n", DisplayName = "help verb")]
    public void Run_MeasuredRun_GivesMillersOutputAndExitZero(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((0, expected, string.Empty), (exitCode, output, error));
    }

    [TestMethod]
    public void Run_Help_PrintsTheMainUsage()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--help");
        (int helpExit, string helpOutput, _) = FakeMillerSystem.Run("help");
        (int shortExit, string shortOutput, _) = FakeMillerSystem.Run("-h");

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, "Usage: mlr [flags] [verb] [verb-dependent options ...] {zero or more file names}\n");
        Assert.EndsWith("Please also see https://miller.readthedocs.io\n", output);
        Assert.AreEqual(539, output.Length);
        Assert.IsEmpty(error);
        Assert.AreEqual((0, output), (helpExit, helpOutput));
        Assert.AreEqual((0, output), (shortExit, shortOutput));
    }

    [TestMethod]
    public void Run_NoArguments_PrintsTheUsageOnStandardErrorAndExitsOne()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run();

        Assert.AreEqual(1, exitCode);
        Assert.IsEmpty(output);
        Assert.AreEqual(539, error.Length);
    }

    [TestMethod]
    public void Run_ListVerbs_PrintsMillersSeventyFourVerbs()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("-l");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(651, output.Length);
        StringAssert.StartsWith(output, "altkv\nbar\nbootstrap\n");
        Assert.EndsWith("unspace\nunsparsify\n", output);
    }

    [TestMethod]
    public void Run_HelpVerb_PrintsEachVerbsNameAndUsage()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("help", "verb", "nosuch", "head", "cat");

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, "mlr: verb \"nosuch\" not found. Please use \"mlr help list-verbs\" for a list.\nhead\nUsage: mlr head [options]\n");
        StringAssert.Contains(output, "-h|--help  Show this message.\ncat\nUsage: mlr cat [options]\n");
    }

    [TestMethod]
    public void Run_VerbHelp_PrintsItsUsage()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--icsv", "head", "--help");

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, "Usage: mlr head [options]\nPasses through the first n records, optionally by category.\n");
        Assert.IsEmpty(error);
    }

    [TestMethod]
    [DataRow(new[] { "--icsv", "--ojson", "nosuchverb", "in.csv" }, "mlr: verb \"nosuchverb\" not found. Please use \"mlr -l\" for a list.\n", DisplayName = "unknown verb")]
    [DataRow(new[] { "--icsv", "--ojson", "cat", "then", "nosuch", "in.csv" }, "mlr: verb \"nosuch\" not found. Please use \"mlr -l\" for a list.\n", DisplayName = "unknown verb after then")]
    [DataRow(new[] { "--c2p", "in.csv" }, "mlr: verb \"in.csv\" not found. Please use \"mlr -l\" for a list.\n", DisplayName = "file without verb")]
    [DataRow(new[] { "--icsv", "head", "-n", "1", "then" }, "mlr: 'then' must have a verb after it.\n", DisplayName = "then at the end")]
    [DataRow(new[] { "--nosuchflag", "cat", "in.csv" }, "mlr: option \"--nosuchflag\" not recognized. Please run \"mlr --help\" for usage information.\n", DisplayName = "unknown main flag")]
    [DataRow(new[] { "--icsv", "--ifs-regex", "(", "cat", "in.csv" }, "mlr: error parsing regexp: missing closing ): `(`\n", DisplayName = "bad field separator regex the CSV reader does not use")]
    [DataRow(new[] { "--icsv", "--ips-regex", "(", "cat", "in.csv" }, "mlr: error parsing regexp: missing closing ): `(`\n", DisplayName = "bad pair separator regex the CSV reader does not use")]
    [DataRow(new[] { "--icsv", "sort", "-q", "a", "in.csv" }, "mlr sort: option \"-q\" not recognized\n", DisplayName = "unknown verb flag")]
    [DataRow(new[] { "--icsv", "head", "-n", "in.csv" }, "mlr head: could not scan flag \"in.csv\" argument \"in.csv\" as int\n", DisplayName = "bad flag value")]
    [DataRow(new[] { "--icsv", "cat", "missing.csv" }, "mlr: open missing.csv: The system cannot find the file specified.\n", DisplayName = "missing file")]
    [DataRow(new[] { "--icsv", "put", "$x=", "in.csv" }, "mlr: cannot parse DSL expression.\nmlr: parse error: unexpected EOF (\"\")\n", DisplayName = "DSL parse error")]
    [DataRow(new[] { "-n", "put", "end{emit nosuch(1)}" }, "mlr: function name not found: nosuch\n", DisplayName = "unknown function")]
    [DataRow(new[] { "-n", "put", "end{print asserting_int(\"x\")}" }, "mlr: is_int type-assertion failed at NR=0 FNR=0 FILENAME=(stdin)\n", DisplayName = "type assertion")]
    [DataRow(new[] { "--icsv", "cat", "rag.csv" }, "mlr: CSV header/data length mismatch 2 != 3 at filename rag.csv row 2\n", DisplayName = "ragged CSV")]
    [DataRow(new[] { "--ijson", "cat", "in.csv" }, "mlr: invalid character 'a' looking for beginning of value\n", DisplayName = "bad JSON")]
    [DataRow(new[] { "-i", "nosuch", "put", "-v", "$x=1", "in.csv" }, "mlr: unrecognized input format \"nosuch\"\n", DisplayName = "unknown input format")]
    [DataRow(new[] { "--icsv", "put", "-f", "nosuch.mlr", "in.csv" }, "mlr put: cannot load DSL expression from file \"nosuch.mlr\": GetFileAttributesEx nosuch.mlr: The system cannot find the file specified.\n", DisplayName = "missing put -f file")]
    [DataRow(new[] { "--icsv", "put", "-y", "then", "nosuch", "in.csv" }, "mlr put: option not recognized\n", DisplayName = "unknown put flag")]
    [DataRow(new[] { "--icsv", "put" }, "mlr put: expression or -f/-e is required\n", DisplayName = "put without program")]
    [DataRow(new[] { "--icsv", "put", "-f" }, "mlr put: option \"-f\" missing argument(s)\n", DisplayName = "put -f without file")]
    [DataRow(new[] { "--icsv", "put", "--ofs" }, "mlr: option \"--ofs\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.\n", DisplayName = "put main flag without value")]
    [DataRow(new[] { "--icsv", "put", "$x=", "then", "nosuch", "in.csv" }, "mlr: verb \"nosuch\" not found. Please use \"mlr -l\" for a list.\n", DisplayName = "verbs scanned before built")]
    [DataRow(new[] { "--icsv", "join", "-j", "a", "-f", "nosuch.dkvp", "in.csv" }, "mlr: open nosuch.dkvp: The system cannot find the file specified.\n", DisplayName = "missing join left file")]
    [DataRow(new[] { "--icsv", "join", "-i", "json", "-j", "a", "-f", "in.csv", "in.csv" }, "mlr: invalid character 'a' looking for beginning of value\n", DisplayName = "bad join left file")]
    [DataRow(new[] { "--icsv", "nothing", "-x" }, "Usage: mlr nothing [options]\nDrops all input records. Useful for testing, or after tee/print/etc. have\nproduced other output.\nOptions:\n-h|--help Show this message.\nmlr nothing: option \"-x\" not recognized\n", DisplayName = "nothing -x")]
    public void Run_MeasuredError_GivesMillersMessageAndExitOne(string[] arguments, string expected)
    {
        FakeMillerSystem system = new();
        system.Files.Files["rag.csv"] = "a,b\n1,2,3\n";

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, arguments);

        Assert.AreEqual((1, string.Empty, expected), (exitCode, output, error));
    }

    [TestMethod]
    public void Run_OutputFormatNotFound_ComesAfterTheVerbsPrintedTheirTrees()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("-o", "nosuch", "put", "-v", "$x=1", "in.csv");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("DSL EXPRESSION:\n$x=1\n\nAST:\n\"block\" [tt:block] [nt:StatementBlock]\n    \"=\" [tt:equals] [nt:Assignment]\n        \"$x\" [tt:field_name] [nt:DirectFieldValue]\n        \"1\" [tt:int_literal] [nt:int_literal]\n\n", output);
        Assert.AreEqual("mlr: output file format \"nosuch\" not found\n", error);
    }

    [TestMethod]
    public void Run_VerbThatPanics_ExitsTwo()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("cat", "then", "head", "-n");

        Assert.AreEqual((2, string.Empty), (exitCode, output));
        StringAssert.StartsWith(error, "panic: runtime error: index out of range");
    }

    [TestMethod]
    [DataRow(true, "-n", "put", "end{print 1}")]
    [DataRow(false, "-n", "put", "end{print | \"c\", 1; @x = asserting_null(1)}")]
    [DataRow(false, "--no-shell", "-n", "put", "end{print 1}")]
    public void Run_AnyEnd_EndsTheCommandsWithTheRunsCancellation(bool isCancelled, params string[] arguments)
    {
        FakeMillerSystem system = new();
        CancellationToken cancellation = new(isCancelled);

        new MillerCommand(system.System).Run(new SnipInvocation(arguments, TextReader.Null, TextWriter.Null, TextWriter.Null, cancellation));

        Assert.AreEqual(cancellation, system.EndedRuns.Single());
    }

    [TestMethod]
    [DataRow("windows/amd64", 1, "mlr: write /dev/stdout: The pipe is being closed.\n")]
    [DataRow("linux/amd64", 141, "")]
    public void Run_ReaderOfTheOutputIsGone_EndsAsMillerDoesOnThePlatform(string platform, int expectedExitCode, string expectedError)
    {
        using StringReader input = new(string.Empty);
        using OutputWithoutReader output = new();
        using StringWriter error = new();
        MillerCommand command = new(new FakeMillerSystem().System with { Platform = platform });

        int exitCode = command.Run(new SnipInvocation(["--icsv", "--ojson", "cat", "in.csv"], input, output, error, CancellationToken.None));

        Assert.AreEqual((expectedExitCode, expectedError), (exitCode, error.ToString()));
    }

    [TestMethod]
    [DataRow("windows/amd64", 0, "-L")]
    [DataRow("linux/amd64", 141, "-L")]
    [DataRow("linux/amd64", 141, "help", "topics")]
    [DataRow("linux/amd64", 141, "sort", "--help")]
    public void Run_ReaderOfTheHelpIsGone_EndsAsMillerDoesOnThePlatform(string platform, int expectedExitCode, params string[] arguments)
    {
        using StringReader input = new(string.Empty);
        using OutputWithoutReader output = new();
        using StringWriter error = new();
        MillerCommand command = new(new FakeMillerSystem().System with { Platform = platform });

        int exitCode = command.Run(new SnipInvocation(arguments, input, output, error, CancellationToken.None));

        Assert.AreEqual((expectedExitCode, string.Empty), (exitCode, error.ToString()));
    }

    /// <summary>Standard output once the program reading it has gone.</summary>
    private sealed class OutputWithoutReader : StringWriter
    {
        public override void Write(char value) => throw new OutputReaderGoneException();

        public override void Write(string? value) => throw new OutputReaderGoneException();
    }
}
