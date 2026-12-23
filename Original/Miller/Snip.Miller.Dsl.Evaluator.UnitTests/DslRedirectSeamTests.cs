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
        Assert.AreEqual("mlr: write fails-on-close.txt: There is not enough space on the disk.\n", error);
        Assert.AreEqual(1, exitCode);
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

    /// <summary>A host whose standard output nobody reads any more.</summary>
    private sealed class OutputWithoutReader : IDslTextOutput
    {
        public void WriteStandardOutput(string text) => throw new OutputReaderGoneException();

        public void WriteStandardOutputAheadOfRecords(string text) => throw new OutputReaderGoneException();

        public void WriteStandardError(string text) => throw new OutputReaderGoneException();
    }
}
