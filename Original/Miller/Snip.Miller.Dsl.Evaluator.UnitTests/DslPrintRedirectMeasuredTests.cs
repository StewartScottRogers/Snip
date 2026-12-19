namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// <c>print</c> and <c>printn</c> redirected with <c>&gt;</c>, <c>&gt;&gt;</c> and <c>|</c>, each pinned to
/// what mlr 6.24.0 printed and wrote over <see cref="DslRun.Input"/>.
/// </summary>
[TestClass]
public sealed class DslPrintRedirectMeasuredTests
{
    [TestMethod]
    [DataRow("print > stderr, $a, $b", "", "1 2\n3 \n5 x7\n")]
    [DataRow("printn > stderr, $a", "", "135")]
    [DataRow("print > stdout, $a", "1\n3\n5\n", "")]
    public void Print_ToAStandardStream_WritesAsAnUnredirectedPrintWould(string program, string expectedOutput, string expectedError)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", program]);

        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Print_ToFiles_WritesAndAppendsTheText()
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", "print > \"p.txt\", $a, $c; printn >> \"q.txt\", \"z\""], fakes: fakes);

        Assert.AreEqual(string.Empty, output + error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("1 hello\n3 world\n5 abc\n", fakes.Files.Contents["p.txt"]);
        Assert.AreEqual("zzz", fakes.Files.Contents["q.txt"]);
    }

    [TestMethod]
    public void Print_ToAFileWithNoArguments_WritesEmptyLines()
    {
        DslTestEnvironment fakes = new();

        (_, _, int exitCode) = DslRun.Run(["put", "-q", "print > \"p.txt\""], fakes: fakes);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("\n\n\n", fakes.Files.Contents["p.txt"]);
    }

    [TestMethod]
    public void Print_PipedToACommand_SendsItTheText()
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", "print | \"cat\", $a"], fakes: fakes);

        Assert.AreEqual(string.Empty, output + error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(("cat", "1\n3\n5\n"), fakes.Pipes.Closed.Single());
    }

    [TestMethod]
    public void Print_WrittenAndAppendedToOneFile_KeepsEachStatementsTextTogether()
    {
        DslTestEnvironment fakes = new();

        (_, _, int exitCode) = DslRun.Run(["put", "-q", "print > \"p.txt\", $a; print >> \"p.txt\", \"z\""], fakes: fakes);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("1\n3\n5\nz\nz\nz\n", fakes.Files.Contents["p.txt"]);
    }

    [TestMethod]
    [DataRow("print > $nosuch, 1", "mlr: output redirection yielded absent, not string\n")]
    [DataRow("print > {}, 1", "mlr: output redirection yielded map, not string\n")]
    public void Print_ToATargetThatIsNotAString_Stops(string program, string expectedError)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", program]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(1, exitCode);
    }
}
