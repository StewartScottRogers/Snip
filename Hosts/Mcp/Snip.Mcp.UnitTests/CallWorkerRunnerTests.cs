using System.ComponentModel;
using System.Text;
using System.Text.Json;

namespace Snip.Mcp;

/// <summary>A call gets its command's whole answer or an error that says why not, and always gives back its process and memory (ADR-0353).</summary>
[TestClass]
public sealed class CallWorkerRunnerTests
{
    private const long Total = 192L * 1024 * 1024;

    private const string Advice = " None of its output is returned. Ask for less, such as a smaller file, fewer records or a program that does not hold them all at once, make fewer calls at the same time, or run snip at the command line.";

    private static readonly JsonElement s_arguments = JsonElement.Parse("""{"arguments":["a"]}""");

    private readonly CallMemoryBudget _budget = new(() => Total / 3 * 4, calls: 2);

    public required TestContext TestContext { get; set; }

    [TestMethod]
    public async Task CallAsync_CommandEnds_ReturnsWhatTheCatalogueDoes()
    {
        SnipToolCatalogue catalogue = CreateCatalogue();
        using InProcessCallWorker worker = InProcessCallWorker.Serving(catalogue);

        CallWorkerAnswer answer = await CallAsync(worker);

        SnipToolResult expected = catalogue.CallTool("snip_sample", s_arguments, TestContext.CancellationToken)!;
        Assert.IsFalse(answer.IsError);
        Assert.AreEqual(expected.ToJson(), Encoding.UTF8.GetString(answer.Json));
        AssertAllGivenBack(worker);
    }

    [TestMethod]
    public async Task CallAsync_Worker_IsToldItsServerAndItsShare()
    {
        (int ServerProcessId, long MemoryLimit)? told = null;
        using InProcessCallWorker worker = new((input, output) =>
            CallWorkerProgram.Run(CreateCatalogue(), input, output, (server, limit) => told = (server, limit)));

        await CallAsync(worker);

        Assert.AreEqual((Environment.ProcessId, Total / 2), told);
    }

    // The part that matters most: whatever part of an answer arrives, none of it is returned.
    [TestMethod]
    public async Task CallAsync_WorkerEndsAfterAnyPartOfItsAnswer_IsAnErrorWithNothingOfIt()
    {
        MemoryStream whole = new();
        CallWorkerMessages.WriteAnswer(whole, CallWorkerAnswer.Of(new SnipToolResult(0, "output", string.Empty, IsError: false)));

        for (int length = 0; length < whole.Length; length++)
        {
            using InProcessCallWorker worker = new((_, output) =>
            {
                output.Write(whole.ToArray(), 0, length);
                return CallWorkerProgram.OutOfMemoryExitCode;
            });

            CallWorkerAnswer answer = await CallAsync(worker);

            AssertError($"snip_sample: stopped, because the command needed more memory than the 96 MB this call was allowed, or than the computer had free.{Advice}", answer);
            AssertAllGivenBack(worker);
        }
    }

    // ADR-0577: the collector may end the worker itself, before anything managed can give it the other code.
    [TestMethod]
    [DataRow(CallWorkerProgram.OutOfMemorySignalExitCode)]
    [DataRow(CallWorkerProgram.OutOfMemoryBreakpointStatus)]
    public async Task CallAsync_WorkerStoppedByItsCollector_SaysThatItNeededTooMuchMemory(int exitCode)
    {
        using InProcessCallWorker worker = new((_, _) => exitCode);

        CallWorkerAnswer answer = await CallAsync(worker);

        AssertError($"snip_sample: stopped, because the command needed more memory than the 96 MB this call was allowed, or than the computer had free.{Advice}", answer);
        AssertAllGivenBack(worker);
    }

    [TestMethod]
    public async Task CallAsync_WorkerDies_SaysWithWhichCodeAndTheLikelyReasons()
    {
        using InProcessCallWorker worker = new((_, _) => -1073741571);

        CallWorkerAnswer answer = await CallAsync(worker);

        AssertError($"snip_sample: stopped, because the process that ran the command ended with code -1073741571 (0xC00000FD) before it answered. Most likely its input or its program is nested too deeply, or it needed more memory than the 96 MB this call was allowed.{Advice}", answer);
        AssertAllGivenBack(worker);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(CallWorkerMessages.MaximumLength + 1)]
    public async Task CallAsync_WorkerWritesSomethingElse_ThrowsWithoutReadingIt(int length)
    {
        using InProcessCallWorker worker = new((_, output) =>
        {
            output.Write(BitConverter.GetBytes(length));
            return 0;
        });

        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => CallAsync(worker));

        AssertAllGivenBack(worker);
    }

    [TestMethod]
    public async Task CallAsync_Cancelled_EndsTheWorker()
    {
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        using ManualResetEventSlim isEnded = new();
        using InProcessCallWorker worker = new((_, _) =>
        {
            // As a command that never looks up: only the end of its process stops it.
            cancellation.Cancel();
            isEnded.Wait(TestContext.CancellationToken);
            return 0;
        })
        {
            OnEnd = isEnded.Set,
        };

        await Assert.ThrowsExactlyAsync<TaskCanceledException>(
            () => new CallWorkerRunner(_budget, new ReadyCallWorkers(() => worker), TimeProvider.System).CallAsync("snip_sample", s_arguments, cancellation.Token));

        AssertAllGivenBack(worker);
    }

    // ADR-0459: as a command that opens a pipe without a writer.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task CallAsync_CommandWaitsForThirtySeconds_EndsTheWorkerAndSaysWhy()
    {
        ElapsingClock clock = new();
        using ManualResetEventSlim isEnded = new();
        using InProcessCallWorker worker = new((_, _) =>
        {
            isEnded.Wait(TestContext.CancellationToken);
            return 0;
        })
        {
            OnEnd = isEnded.Set,
            MeasureProcessorTime = () => TimeSpan.FromMilliseconds(49),
        };

        CallWorkerAnswer answer = await CallAsync(worker, clock);

        AssertError("snip_sample: stopped, because the command did nothing but wait for 30 seconds. Most likely a file it was to read is a pipe that nothing writes to, a terminal or another device, or is on a network drive that does not answer. None of its output is returned. Name a regular file, pass the text as standardInput, or run snip at the command line, which waits.", answer);
        Assert.AreEqual(TimeSpan.FromSeconds(30), clock.Elapsed);
        AssertAllGivenBack(worker);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task CallAsync_CommandWorksForAnHour_ReturnsItsAnswer()
    {
        ElapsingClock clock = new();
        using ManualResetEventSlim hasWorkedForAnHour = new();
        using InProcessCallWorker worker = new((input, output) =>
        {
            hasWorkedForAnHour.Wait(TestContext.CancellationToken);
            return CallWorkerProgram.Run(CreateCatalogue(), input, output, (_, _) => { });
        })
        {
            MeasureProcessorTime = () =>
            {
                if (clock.Elapsed >= TimeSpan.FromHours(1))
                {
                    // Or the samples would go on to the two hours of ADR-0580 while the command still answers.
                    clock.Stop();
                    hasWorkedForAnHour.Set();
                }

                return clock.Elapsed / 100;
            },
        };

        CallWorkerAnswer answer = await CallAsync(worker, clock);

        Assert.IsFalse(answer.IsError);
        AssertAllGivenBack(worker);
    }

    // ADR-0580: as a worker that goes round for ever at its memory limit, using processor time all the while.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task CallAsync_CommandWorksWithoutEnd_EndsTheWorkerAfterTwoHoursAndSaysWhy()
    {
        ElapsingClock clock = new();
        using ManualResetEventSlim isEnded = new();
        using InProcessCallWorker worker = new((_, _) =>
        {
            isEnded.Wait(TestContext.CancellationToken);
            return 0;
        })
        {
            OnEnd = isEnded.Set,
            MeasureProcessorTime = () => clock.Elapsed,
        };

        CallWorkerAnswer answer = await CallAsync(worker, clock);

        AssertError("snip_sample: stopped, because the command had not ended after 2 hours. None of its output is returned. Ask for less, or run snip at the command line, which has no such limit.", answer);
        Assert.AreEqual(TimeSpan.FromHours(2), clock.Elapsed);
        AssertAllGivenBack(worker);
    }

    [TestMethod]
    public async Task CallAsync_Worker_HasEndedBeforeItsMemoryIsGivenBack()
    {
        long? secondShareWhileEnding = null;
        using InProcessCallWorker worker = new((_, _) => 1)
        {
            OnEnd = () =>
            {
                using CallMemoryShare? share = _budget.TryTake();
                secondShareWhileEnding = share?.Bytes;
            },
        };

        await CallAsync(worker);

        Assert.AreEqual(64L * 1024 * 1024, secondShareWhileEnding);
    }

    [TestMethod]
    public async Task CallAsync_NoMemoryIsFree_StartsNothingAndSaysToCallAgain()
    {
        CallWorkerRunner runner = new(new CallMemoryBudget(() => 0, calls: 1), new ReadyCallWorkers(() => throw new AssertFailedException("A worker was started.")), TimeProvider.System);

        CallWorkerAnswer answer = await runner.CallAsync("snip_sample", s_arguments, TestContext.CancellationToken);

        AssertError("snip_sample: not started, because less than the 32 MB a call is started with is left: too little memory is free, or the calls in progress may take the rest. Call again later, or when one of them has been answered.", answer);
    }

    [TestMethod]
    public async Task CallAsync_ProcessCannotBeStarted_SaysWhy()
    {
        foreach (Exception exception in new Exception[] { new Win32Exception(5, "Access is denied."), new IOException("Access is denied.") })
        {
            CallWorkerRunner runner = new(_budget, new ReadyCallWorkers(() => throw exception), TimeProvider.System);

            CallWorkerAnswer answer = await runner.CallAsync("snip_sample", s_arguments, TestContext.CancellationToken);

            AssertError("snip_sample: not started, because the process that runs the command could not be: Access is denied.", answer);
            AssertShareIsFree();
        }
    }

    [TestMethod]
    public async Task CallAsync_ToolsAreSwitchedOff_StartsNothingAndSaysHowToTurnThemOn()
    {
        ToolsOffSwitch offSwitch = new(_ => "local", "home", _ => true);
        CallWorkerRunner runner = new(_budget, new ReadyCallWorkers(() => throw new AssertFailedException("A worker was started.")), TimeProvider.System, offSwitch);

        CallWorkerAnswer answer = await runner.CallAsync("snip_sample", s_arguments, TestContext.CancellationToken);

        AssertError($"snip_sample: not run, because snip-mcp is switched off by the file {offSwitch.FilePath}. Everything else works as before, and so does snip at the command line. Delete the file to turn it on again.", answer);
        AssertShareIsFree();
    }

    [TestMethod]
    public async Task CallAsync_NoWorkerThreeTimesInARow_GoesOffLineAndTriesNoMore()
    {
        int starts = 0;
        CallWorkerRunner runner = new(_budget, new ReadyCallWorkers(() => { starts++; throw new IOException("Gone."); }), TimeProvider.System, new ToolsOffSwitch(_ => null, "home", _ => false));
        for (int call = 0; call < CallWorkerRunner.FailuresBeforeOffLine; call++)
        {
            await runner.CallAsync("snip_sample", s_arguments, TestContext.CancellationToken);
        }

        int startsBefore = starts;

        CallWorkerAnswer answer = await runner.CallAsync("snip_sample", s_arguments, TestContext.CancellationToken);

        AssertError("snip_sample: not run, because snip-mcp is off line: the process that runs a command could not be started 3 times in a row. Everything else works as before, and so does snip at the command line. Update Snippy.Snip.Mcp or start the server again to try again.", answer);
        Assert.AreEqual(startsBefore, starts);
    }

    [TestMethod]
    public async Task CallAsync_AWorkerStartsBetweenFailures_CountsAnew()
    {
        SnipToolCatalogue catalogue = CreateCatalogue();
        bool fails = true;
        using InProcessCallWorker worker = InProcessCallWorker.Serving(catalogue);
        CallWorkerRunner runner = new(_budget, new ReadyCallWorkers(_ => fails ? throw new IOException("Gone.") : worker), TimeProvider.System);
        await runner.CallAsync("snip_sample", s_arguments, TestContext.CancellationToken);
        await runner.CallAsync("snip_sample", s_arguments, TestContext.CancellationToken);
        fails = false;
        await runner.CallAsync("snip_sample", s_arguments, TestContext.CancellationToken);
        fails = true;
        await runner.CallAsync("snip_sample", s_arguments, TestContext.CancellationToken);

        CallWorkerAnswer answer = await runner.CallAsync("snip_sample", s_arguments, TestContext.CancellationToken);

        AssertError("snip_sample: not started, because the process that runs the command could not be: Gone.", answer);
    }

    private static SnipToolCatalogue CreateCatalogue() => new(
    [
        new FakeCommand((_, invocation) =>
        {
            invocation.Output.Write("ran é " + string.Join(' ', invocation.Arguments));
            return 1;
        }),
    ]);

    private Task<CallWorkerAnswer> CallAsync(InProcessCallWorker worker, TimeProvider? clock = null) =>
        new CallWorkerRunner(_budget, new ReadyCallWorkers(() => worker), clock ?? TimeProvider.System).CallAsync("snip_sample", s_arguments, TestContext.CancellationToken);

    private static void AssertError(string standardError, CallWorkerAnswer answer)
    {
        Assert.IsTrue(answer.IsError);
        Assert.AreEqual(new SnipToolResult(2, string.Empty, standardError, IsError: true).ToJson(), Encoding.UTF8.GetString(answer.Json));
    }

    private void AssertAllGivenBack(InProcessCallWorker worker)
    {
        Assert.IsTrue(worker.IsEnded);
        Assert.IsTrue(worker.IsDisposed);
        AssertShareIsFree();
    }

    private void AssertShareIsFree()
    {
        using CallMemoryShare? share = _budget.TryTake();
        Assert.AreEqual(Total / 2, share?.Bytes);
    }
}
