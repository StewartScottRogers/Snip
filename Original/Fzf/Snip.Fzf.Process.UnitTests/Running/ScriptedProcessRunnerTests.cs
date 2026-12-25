using System.Text;

namespace Snip.Fzf.Process.Running;

[TestClass]
public sealed class ScriptedProcessRunnerTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task RunAsync_ScriptedResults_ReturnsThemInOrderAndRecordsRequests()
    {
        ScriptedProcessRunner runner = new ScriptedProcessRunner()
            .Respond(FzfProcessResult.Exited(0, "first\n"))
            .Respond(new FzfProcessResult(3, Encoding.UTF8.GetBytes("out"), Encoding.UTF8.GetBytes("err")));
        FzfProcessRequest first = new(FzfCommandLine.Of("sh", "-c", "echo first")) { Environment = [new("FZF_QUERY", "q")] };
        FzfProcessRequest second = new(FzfCommandLine.Of("sh", "-c", "exit 3"));

        FzfProcessResult firstResult = await runner.RunAsync(first, TestContext.CancellationToken);
        FzfProcessResult secondResult = await runner.RunAsync(second, TestContext.CancellationToken);

        Assert.AreEqual("first\n", firstResult.StandardOutputText);
        Assert.AreEqual(3, secondResult.ExitCode);
        Assert.AreEqual("err", Encoding.UTF8.GetString(secondResult.StandardError.Span));
        CollectionAssert.AreEqual(new[] { first, second }, runner.Requests.ToArray());
        Assert.AreEqual("q", runner.Requests[0].Environment.Single().Value);
    }

    [TestMethod]
    public async Task RunAsync_NothingScripted_ExitsZeroWithNoOutput()
    {
        ScriptedProcessRunner runner = new();

        FzfProcessResult result = await runner.RunAsync(new FzfProcessRequest(FzfCommandLine.Of("true")), TestContext.CancellationToken);

        Assert.AreEqual(0, result.ExitCode);
        Assert.IsTrue(result.StandardOutput.IsEmpty);
        Assert.IsTrue(result.Succeeded);
    }

    [TestMethod]
    public async Task RunAsync_StreamedOutput_FeedsReaderAndReturnsNoCapturedOutput()
    {
        ScriptedProcessRunner runner = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "a\nb\n"));
        string? streamed = null;
        FzfProcessRequest request = new(FzfCommandLine.Of("sh", "-c", "printf 'a\\nb\\n'"))
        {
            StandardOutput = FzfOutputMode.Stream,
            StandardOutputReader = async (stream, cancellationToken) =>
            {
                using StreamReader reader = new(stream);
                streamed = await reader.ReadToEndAsync(cancellationToken);
            },
        };

        FzfProcessResult result = await runner.RunAsync(request, TestContext.CancellationToken);

        Assert.AreEqual("a\nb\n", streamed);
        Assert.IsTrue(result.StandardOutput.IsEmpty);
    }

    [TestMethod]
    [DataRow(FzfOutputMode.Inherit, FzfOutputMode.Inherit)]
    [DataRow(FzfOutputMode.Discard, FzfOutputMode.Discard)]
    [DataRow(FzfOutputMode.Capture, FzfOutputMode.MergeIntoStandardOutput)]
    public async Task RunAsync_UncapturedStreams_ReturnsThemEmpty(FzfOutputMode output, FzfOutputMode error)
    {
        ScriptedProcessRunner runner = new ScriptedProcessRunner().Respond(new FzfProcessResult(0, Encoding.UTF8.GetBytes("out"), Encoding.UTF8.GetBytes("err")));
        FzfProcessRequest request = new(FzfCommandLine.Of("x")) { StandardOutput = output, StandardError = error };

        FzfProcessResult result = await runner.RunAsync(request, TestContext.CancellationToken);

        Assert.AreEqual(output == FzfOutputMode.Capture, !result.StandardOutput.IsEmpty);
        Assert.IsTrue(result.StandardError.IsEmpty);
    }

    [TestMethod]
    public async Task RunAsync_RespondUntilCancelled_ThrowsWhenCancelled()
    {
        ScriptedProcessRunner runner = new ScriptedProcessRunner().RespondUntilCancelled();
        using CancellationTokenSource cancellation = new();

        Task<FzfProcessResult> running = runner.RunAsync(new FzfProcessRequest(FzfCommandLine.Of("sleep", "100")), cancellation.Token);
        await cancellation.CancelAsync();

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => running);
        Assert.HasCount(1, runner.Requests);
    }

    [TestMethod]
    public async Task RunAsync_CancelledByItsReader_ThrowsInsteadOfReturningTheResult()
    {
        ScriptedProcessRunner runner = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "a\n"));
        using CancellationTokenSource cancellation = new();
        FzfProcessRequest request = new(FzfCommandLine.Of("x"))
        {
            StandardOutput = FzfOutputMode.Stream,
            StandardOutputReader = (_, _) => cancellation.CancelAsync(),
        };

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => runner.RunAsync(request, cancellation.Token));
    }

    [TestMethod]
    public async Task RunAsync_AlreadyCancelled_ThrowsWithoutRecording()
    {
        ScriptedProcessRunner runner = new();
        using CancellationTokenSource cancellation = new();
        await cancellation.CancelAsync();

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => runner.RunAsync(new FzfProcessRequest(FzfCommandLine.Of("x")), cancellation.Token));
        Assert.IsEmpty(runner.Requests);
    }

    [TestMethod]
    public async Task RunAsync_InvalidRequest_Throws()
    {
        ScriptedProcessRunner runner = new();

        await Assert.ThrowsExactlyAsync<ArgumentException>(
            () => runner.RunAsync(new FzfProcessRequest(FzfCommandLine.Of("x")) { StandardOutput = FzfOutputMode.Stream }, TestContext.CancellationToken));
    }

    [TestMethod]
    public void Respond_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new ScriptedProcessRunner().Respond(null!));
    }
}
