namespace Snip.Fzf.Process.Running;

/// <summary>Runs real shells whose streamed output is no longer read, as when a filter's own output has lost its reader.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class SystemProcessRunnerStreamedOutputTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);

    public required TestContext TestContext { get; init; }

    [TestMethod]
    [TestCategory("Integration")]
    [DataRow(true)]
    [DataRow(false)]
    public async Task RunAsync_CancelledAfterItsReaderStoppedReading_EndsTheCommandThatStillPrints(bool newProcessGroup)
    {
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        TaskCompletionSource readerReturned = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FzfProcessRequest request = RequestFor("for /l %i in (1,0,2) do @echo x", "while :; do echo x; done", newProcessGroup) with
        {
            StandardOutputReader = async (output, token) =>
            {
                await output.ReadExactlyAsync(new byte[1], token);
                readerReturned.SetResult();
            },
        };

        Task run = new SystemProcessRunner().RunAsync(request, cancellation.Token);
        await readerReturned.Task.WaitAsync(Timeout, TestContext.CancellationToken);

        // Gives the command time to fill a pipe that nobody reads. The test passes too when a busy computer has not filled it by then.
        await Task.Delay(500, TestContext.CancellationToken);
        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => run.WaitAsync(Timeout, CancellationToken.None));
    }

    [TestMethod]
    [TestCategory("Integration")]
    [DataRow(true)]
    [DataRow(false)]
    public async Task RunAsync_CancelledAfterTheCommandEndedAndBeforeItsReaderReturned_ThrowsInsteadOfReturningTheResult(bool newProcessGroup)
    {
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        FzfProcessRequest request = RequestFor("exit 3", "exit 3", newProcessGroup) with
        {
            StandardOutputReader = async (output, token) =>
            {
                await output.CopyToAsync(Stream.Null, token);

                // The output ends just before the process does. The test passes too when the process is still there.
                await Task.Delay(300, token);
                await cancellation.CancelAsync();
            },
        };

        Task run = new SystemProcessRunner().RunAsync(request, cancellation.Token);

        await Assert.ThrowsAsync<OperationCanceledException>(() => run.WaitAsync(Timeout, CancellationToken.None));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task RunAsync_ReaderReturnsAtOnce_DropsTheRestAndReturnsTheExitCode()
    {
        FzfProcessRequest request = RequestFor("(for /l %i in (1,1,20000) do @echo 0123456789)& exit 3", "i=0; while [ $i -lt 20000 ]; do echo 0123456789; i=$((i+1)); done; exit 3", newProcessGroup: true) with
        {
            StandardOutputReader = (_, _) => Task.CompletedTask,
        };

        FzfProcessResult result = await new SystemProcessRunner().RunAsync(request, TestContext.CancellationToken).WaitAsync(Timeout, TestContext.CancellationToken);

        Assert.AreEqual(3, result.ExitCode);
    }

    private static FzfProcessRequest RequestFor(string windowsCommand, string unixCommand, bool newProcessGroup) =>
        new(OperatingSystem.IsWindows()
            ? new FzfCommandLine("cmd", [], $"/s/c \"{windowsCommand}\"", newProcessGroup)
            : new FzfCommandLine("sh", ["-c", unixCommand], null, newProcessGroup))
        {
            StandardOutput = FzfOutputMode.Stream,
        };
}
