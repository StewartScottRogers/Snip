using System.Text;

namespace Snip.Conformance;

/// <summary>Runs real child processes. git is the program run, because every machine that builds Snip has it.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class ChildProcessRunnerTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task RunAsync_StandardInput_ArrivesByteForByte()
    {
        ProcessCommand command = Git("hash-object", "--stdin") with { StandardInput = "hello\n"u8.ToArray() };

        ProcessResult result = await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);

        // git's published hash of a blob holding "hello" and one line feed.
        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("ce013625030ba8dba906f756967f9e9ca394464a\n", Encoding.UTF8.GetString(result.StandardOutput.Span));
        Assert.IsTrue(result.StandardError.IsEmpty);
    }

    [TestMethod]
    public async Task RunAsync_ProgramFails_ReturnsItsExitCodeAndStandardError()
    {
        ProcessResult result = await new ChildProcessRunner().RunAsync(Git("--no-such-option"), TestContext.CancellationToken);

        Assert.AreEqual(129, result.ExitCode);
        Assert.IsTrue(result.StandardOutput.IsEmpty);
        Assert.IsTrue(result.StandardError.Span.StartsWith("unknown option: --no-such-option"u8));
    }

    [TestMethod]
    public async Task RunAsync_ProgramNeverReadsLargeInput_StillReturnsItsResult()
    {
        ProcessCommand command = Git("--version") with { StandardInput = new byte[4 * 1024 * 1024] };

        ProcessResult result = await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);

        Assert.AreEqual(0, result.ExitCode);
    }

    [TestMethod]
    public async Task RunAsync_CancelledWhileRunning_Throws()
    {
        using CancellationTokenSource cancellation = new(TimeSpan.FromMilliseconds(500));

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new ChildProcessRunner().RunAsync(Git("-c", "alias.wait=!sleep 10", "wait"), cancellation.Token));
    }

    private static ProcessCommand Git(params string[] arguments) => new("git", arguments, Path.GetTempPath());
}
