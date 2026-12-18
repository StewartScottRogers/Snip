namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// How redirects use their seams where mlr's answer depends on the host: a command that cannot start, a
/// file that cannot be closed, and redirects mlr's grammar refuses.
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
    [DataRow("edump > \"x\", 1")]
    [DataRow("emit1 > \"x\", {\"a\":1}")]
    public void ARedirectMlrsGrammarRefuses_FailsToParse(string program)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", program]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("mlr: cannot parse DSL expression.\nmlr: parse error: unexpected op_gt (\">\")\n", error);
        Assert.AreEqual(1, exitCode);
    }
}
