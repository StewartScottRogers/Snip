using Snip.StandardStreams;

namespace Snip.Console;

/// <summary>What each command line ends with when standard output is full, as each pinned upstream does on /dev/full.</summary>
[TestClass]
public sealed class UnwritableOutputTests
{
    private const string Full = "No space left on device";

    [TestMethod]
    [DataRow("diff a b", 2, "diff: standard output: No space left on device\n")]
    [DataRow("find .", 1, "")]
    [DataRow("search a", 2, "rg: No space left on device (os error 28)\n")]
    [DataRow("fuzzy --version", 0, "")]
    [DataRow("duplicates -r .", 0, "")]
    [DataRow("disk -n .", 0, "")]
    [DataRow("disk -o- .", 1, "Error: scanning dir: write /dev/stdout: no space left on device\n")]
    [DataRow("disk -o - .", 1, "Error: scanning dir: write /dev/stdout: no space left on device\n")]
    [DataRow("disk --output-file=- .", 1, "Error: scanning dir: write /dev/stdout: no space left on device\n")]
    [DataRow("list -l", 0, "")]
    [DataRow("view a", 1, "\u001b[31m[bat error]\u001b[0m: No space left on device (os error 28)\n")]
    [DataRow("csv csvcut a", 120, "Exception ignored while flushing sys.stdout:\nOSError: [Errno 28] No space left on device\n")]
    [DataRow("json -n 1", 2, "jq: error: writing output failed: No space left on device\n")]
    [DataRow("data -n put", 1, "mlr: write /dev/stdout: no space left on device\n")]
    [DataRow("--help", 2, "snip: standard output: No space left on device\n")]
    [DataRow("", 2, "snip: standard output: No space left on device\n")]
    public void RunWhileOutputIsWritten_OutputFull_EndsAsTheUpstreamDoes(string commandLine, int exitCode, string message)
    {
        using StringWriter error = new();

        int code = Program.RunWhileOutputIsWritten(
            commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries), error, () => throw new OutputWriteFailedException(Full, 28));

        Assert.AreEqual(exitCode, code);
        Assert.AreEqual(message, error.ToString());
    }

    [TestMethod]
    public void RunWhileOutputIsWritten_SystemSaysNothing_StillEndsWithTheUpstreamsCode()
    {
        using StringWriter error = new();

        int code = Program.RunWhileOutputIsWritten(["data"], error, () => throw new OutputWriteFailedException(string.Empty, 5));

        Assert.AreEqual(1, code);
        Assert.AreEqual("mlr: write /dev/stdout: \n", error.ToString());
    }

    [TestMethod]
    public void RunWhileOutputIsWritten_StandardErrorFullToo_StillEndsWithTheExitCode()
    {
        using FullWriter error = new();

        int code = Program.RunWhileOutputIsWritten(["diff"], error, () => throw new OutputWriteFailedException(Full, 28));

        Assert.AreEqual(2, code);
    }

    [TestMethod]
    public void RunWhileOutputIsWritten_OutputTaken_GivesTheCommandsExitCode() =>
        Assert.AreEqual(7, Program.RunWhileOutputIsWritten(["diff"], TextWriter.Null, () => 7));

    private sealed class FullWriter : StringWriter
    {
        public override void Write(string? value) => throw new IOException(Full);
    }
}
