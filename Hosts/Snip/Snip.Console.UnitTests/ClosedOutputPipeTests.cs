using Snip.StandardStreams;

namespace Snip.Console;

[TestClass]
public sealed class ClosedOutputPipeTests
{
    private static readonly OutputPipeClosedException Closed = new("The pipe is being closed.");

    // Each was measured on the pinned upstream with its reader gone after one byte; duplicates and csv have no pinned binary.
    [TestMethod]
    [DataRow("find", 1, 1)]
    [DataRow("search", 0, 0)]
    [DataRow("view", 0, 0)]
    [DataRow("json", 2, 141)]
    [DataRow("data", 1, 141)]
    [DataRow("list", 0, 141)]
    [DataRow("disk", 0, 141)]
    [DataRow("fuzzy", 0, 141)]
    [DataRow("duplicates", 0, 141)]
    [DataRow("csv", 0, 141)]
    [DataRow("--help", 0, 0)]
    [DataRow(null, 0, 0)]
    public void End_AnyCommand_ReturnsItsUpstreamsExitCode(string? command, int onWindows, int onUnix)
    {
        Assert.AreEqual(onWindows, ClosedOutputPipe.End(command, isWindows: true, TextWriter.Null));
        Assert.AreEqual(onUnix, ClosedOutputPipe.End(command, isWindows: false, TextWriter.Null));
    }

    [TestMethod]
    [DataRow("json", "jq: error: writing output failed: Invalid argument\n")]
    [DataRow("data", "mlr: write /dev/stdout: The pipe is being closed.\n")]
    [DataRow("find", "")]
    public void End_OnWindows_WritesWhatItsUpstreamWrites(string command, string expected)
    {
        using StringWriter error = new();

        ClosedOutputPipe.End(command, isWindows: true, error);

        Assert.AreEqual(expected, error.ToString());
    }

    [TestMethod]
    [DataRow("json")]
    [DataRow("data")]
    public void End_OffWindows_WritesNothing(string command)
    {
        using StringWriter error = new();

        ClosedOutputPipe.End(command, isWindows: false, error);

        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public void IsCauseOf_TheClosedPipeAtAnyDepth_IsTrue()
    {
        Assert.IsTrue(ClosedOutputPipe.IsCauseOf(Closed));
        Assert.IsTrue(ClosedOutputPipe.IsCauseOf(new InvalidOperationException("outer", Closed)));
        Assert.IsTrue(ClosedOutputPipe.IsCauseOf(new AggregateException(new IOException("other"), Closed)));
    }

    [TestMethod]
    public void IsCauseOf_AnotherFailure_IsFalse()
    {
        Assert.IsFalse(ClosedOutputPipe.IsCauseOf(new IOException("No space left on device")));
        Assert.IsFalse(ClosedOutputPipe.IsCauseOf(new AggregateException(new IOException("other"))));
    }
}
