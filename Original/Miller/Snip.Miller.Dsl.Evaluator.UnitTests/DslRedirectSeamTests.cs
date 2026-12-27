using Snip.Miller.Dsl.Evaluator.Runtime;
using Snip.StandardStreams;

namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// How redirects use their seams where mlr's answer depends on the host: a command that cannot start, a
/// file that cannot be closed, a format the host has not ported, and redirects mlr's grammar refuses.
/// </summary>
[TestClass]
public sealed class DslRedirectSeamTests
{
    [TestMethod]
    public void Print_PipedToACommandThatCannotStart_StopsWithMlrsWording()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", "print | \"nosuch\", $a"]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("mlr: could not launch command \"nosuch\" for pipe-to: exec: \"nosuch\": executable file not found in %PATH%\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Print_ToAFileThatCannotBeClosed_StopsAtEndOfStream()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", "print > \"fails-on-close.txt\", $a"]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("mlr: error on end-of-stream close: write fails-on-close.txt: There is not enough space on the disk.\n", error);
        Assert.AreEqual(1, exitCode);
    }

    /// <summary>mlr's <c>print</c> and <c>dump</c> stop at the write that fails; its record writers find it out at the end (measured with <c>/dev/full</c>).</summary>
    [TestMethod]
    [DataRow("print > \"full.txt\", $a", "mlr: write full.txt: no space left on device\n")]
    [DataRow("dump > \"full.txt\", $*", "mlr: write full.txt: no space left on device\n")]
    [DataRow("tee > \"full.txt\", $*", "mlr: error on end-of-stream close: write full.txt: no space left on device\n")]
    [DataRow("emit > \"full.txt\", $*", "mlr: error on end-of-stream close: write full.txt: no space left on device\n")]
    public void Redirect_ToAFullDisk_StopsAsMlr(string program, string expected)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", program]);

        Assert.AreEqual((string.Empty, expected, 1), (output, error, exitCode));
    }

    /// <summary>mlr would lose what the other outputs still hold. A standard stream gets nothing after the failure, as in mlr.</summary>
    [TestMethod]
    public void Close_OneOutputFails_WritesTheOtherFilesAndCommandsWhole()
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(
            ["put", "-q", "print > \"fails-on-close.txt\", $a; print > \"x.txt\", $a; print | \"cat\", $a; tee > stdout, $*; print > \"fails-on-close.txt\", $b"], fakes: fakes);

        Assert.AreEqual((string.Empty, "mlr: error on end-of-stream close: write fails-on-close.txt: There is not enough space on the disk.\n", 1), (output, error, exitCode));
        Assert.AreEqual("1\n3\n5\n", fakes.Files.Contents["x.txt"]);
        Assert.AreEqual(("cat", "1\n3\n5\n"), fakes.Pipes.Closed.Single());
    }

    [TestMethod]
    public void Close_TwoOutputsOfAStatementFail_ReportsBoth()
    {
        const string Line = "mlr: error on end-of-stream close: write {0}: There is not enough space on the disk.\n";

        (_, string error, int exitCode) = DslRun.Run(["put", "-q", "tee > $a == 1 ? \"fails-on-close.txt\" : \"fails-too.txt\", $*"]);

        Assert.AreEqual((Line.Replace("{0}", "fails-too.txt", StringComparison.Ordinal) + Line.Replace("{0}", "fails-on-close.txt", StringComparison.Ordinal), 1), (error, exitCode));
    }

    [TestMethod]
    public void Emit_ToStandardErrorThenAFile_ClosesInProgramOrder()
    {
        DslTestEnvironment fakes = new();

        (_, string error, int exitCode) = DslRun.Run(["put", "-q", "end { emit > stderr, {\"a\": 1}; emit | \"cat\", {\"b\": 2} }"], fakes: fakes);

        Assert.AreEqual("a=1\n", error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(("cat", "b=2\n"), fakes.Pipes.Closed.Single());
    }

    [TestMethod]
    [DataRow("put", "tee > stdout, $*", DisplayName = "tee")]
    [DataRow("put", "print \"lost\"; emit > \"x.txt\", $*", DisplayName = "emit, after a print")]
    [DataRow("put", "func f(x) { emit > stdout, {\"a\": x}; return x } $y = f(1)", DisplayName = "emit in a function")]
    [DataRow("filter", "tee > stdout, $*; true", DisplayName = "filter")]
    public void Redirect_ToAFormatTheHostHasNotPorted_StopsWithTheHostsTextAndExitCode(string verb, string program)
    {
        DslTestEnvironment fakes = new();
        fakes.RecordWriters.Refusal = new MillerDslException("snip data: the fake format is not yet ported from Miller.\n") { ExitCode = 2 };

        (string output, string error, int exitCode) = DslRun.Run([verb, "-q", program], fakes: fakes);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("snip data: the fake format is not yet ported from Miller.\n", error);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    [DataRow("edump > \"x\", 1")]
    [DataRow("emit1 > \"x\", {\"a\":1}")]
    public void ARedirectMlrsGrammarRefuses_FailsToParse(string program)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", program]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("mlr: cannot parse DSL expression.\nmlr: parse error: unexpected op_gt (\">\")\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Close_ReaderOfStandardOutputHasGone_IsLeftToTheHost()
    {
        DslVerbEnvironment environment = new DslTestEnvironment().Environment with { TextOutput = new OutputWithoutReader() };
        DslOutputHandlerManager manager = new(DslRedirectKind.StandardOutput, environment, []);
        manager.WriteText("a\n", "stdout");

        Assert.ThrowsExactly<OutputReaderGoneException>(manager.Close);
    }

    [TestMethod]
    public void WriteText_ReaderOfTheOutputHasGone_IsLeftToTheHost()
    {
        DslVerbEnvironment environment = new DslTestEnvironment().Environment;
        DslOutputHandlerManager manager = new(DslRedirectKind.Write, environment with { Redirects = environment.Redirects with { Files = new FilesWithoutReader() } }, []);

        Assert.ThrowsExactly<OutputReaderGoneException>(() => manager.WriteText("a\n", "x"));
    }

    /// <summary>Files that are the standard output nobody reads any more.</summary>
    private sealed class FilesWithoutReader : IDslOutputFiles
    {
        public TextWriter Open(string path, bool append) => new Writer();

        private sealed class Writer : StringWriter
        {
            public override void Write(string? value) => throw new OutputReaderGoneException();
        }
    }

    /// <summary>A host whose standard output nobody reads any more.</summary>
    private sealed class OutputWithoutReader : IDslTextOutput
    {
        public void WriteStandardOutput(string text) => throw new OutputReaderGoneException();

        public void WriteStandardOutputAheadOfRecords(string text) => throw new OutputReaderGoneException();

        public void WriteStandardError(string text) => throw new OutputReaderGoneException();

        public void WriteErrorMessage(string text) => throw new OutputReaderGoneException();
    }
}
