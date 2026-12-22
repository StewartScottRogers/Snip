using System.Text;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Source.Reading;

namespace Snip.Fzf.Source.Commands;

// Measured with fzf 0.76.0 on Linux under tmux (2026-12-21), by capturing the screen while the commands ran.
[TestClass]
public sealed class FzfCommandSourceTests
{
    private static readonly FzfShell Shell = FzfShell.Choose(FzfPlatform.Unix, "/bin/sh", string.Empty);
    private static readonly FzfReadSettings Lines = new();

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void Constructor_NullArgument_Throws()
    {
        ScriptedProcessRunner runner = new();
        ManualTimeProvider clock = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfCommandSource(null!, Shell, Lines, clock));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfCommandSource(runner, null!, Lines, clock));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfCommandSource(runner, Shell, null!, clock));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfCommandSource(runner, Shell, Lines, null!));
    }

    [TestMethod]
    public void Requests_NullCommand_Throw()
    {
        FzfCommandSource source = new(new ScriptedProcessRunner(), Shell, Lines, new ManualTimeProvider());

        Assert.ThrowsExactly<ArgumentNullException>(() => source.Start(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => source.Reload(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => source.ReloadSync(null!));
    }

    [TestMethod]
    public async Task Start_CommandPrintingLines_ShowsThemThenEnds()
    {
        ScriptedProcessRunner runner = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "a\nb"));
        await using Session session = Run(runner, Lines);

        session.Source.Start(Command("list"));

        Assert.AreEqual("replace a|b", await session.NextAsync());
        Assert.AreEqual("end", await session.NextAsync());
    }

    [TestMethod]
    public async Task Start_Command_RunsThroughTheShellWithNoInputAndDiscardsStandardError()
    {
        // Measured: readlink /proc/self/fd/2 /proc/self/fd/0 as FZF_DEFAULT_COMMAND lists /dev/null twice.
        ScriptedProcessRunner runner = new();
        await using Session session = Run(runner, Lines);
        KeyValuePair<string, string>[] environment = [new("FZF_QUERY", "q")];

        session.Source.Start(new FzfSourceCommand("list 'x y'", environment));
        await session.NextAsync();

        FzfProcessRequest request = runner.Requests.Single();
        Assert.AreEqual("/bin/sh", request.CommandLine.Program);
        CollectionAssert.AreEqual(new[] { "-c", "list 'x y'" }, request.CommandLine.Arguments.ToArray());
        Assert.IsTrue(request.CommandLine.NewProcessGroup);
        Assert.AreSame(environment, request.Environment);
        Assert.AreEqual(FzfInputMode.None, request.StandardInputMode);
        Assert.AreEqual(FzfOutputMode.Discard, request.StandardError);
    }

    [TestMethod]
    public async Task Start_Read0_EndsRecordsAtNul()
    {
        // Measured: FZF_DEFAULT_COMMAND='printf "a\nb\0c\0"' fzf --read0 shows two items, the first of two lines.
        ScriptedProcessRunner runner = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "a\nb\0c\0"));
        await using Session session = Run(runner, new FzfReadSettings { Delimiter = 0 });

        session.Source.Start(Command("list"));

        Assert.AreEqual("replace a\nb|c", await session.NextAsync());
    }

    [TestMethod]
    public async Task Start_Sync_ShowsEverythingAtTheEnd()
    {
        ScriptedProcessRunner runner = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "a\nb\nc\n"));
        await using Session session = Run(runner, new FzfReadSettings { HoldsUntilEnd = true, ChunkSize = 2 });

        session.Source.Start(Command("list"));

        Assert.AreEqual("replace a|b|c end", await session.NextAsync());
    }

    [TestMethod]
    public async Task Reload_UnderSync_StillShowsRecordsAsTheyArrive()
    {
        // Measured: under --sync, reload(echo new1; sleep 1.5; echo new2) shows new1 at once.
        ScriptedProcessRunner runner = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "new1\n"));
        await using Session session = Run(runner, new FzfReadSettings { HoldsUntilEnd = true });

        session.Source.Reload(Command("again"));

        Assert.AreEqual("replace new1", await session.NextAsync());
        Assert.AreEqual("end", await session.NextAsync());
    }

    [TestMethod]
    public async Task Reload_KeepsOldItemsUntilTheFirstNewOne()
    {
        ManualTimeProvider clock = new();
        ScriptedStream output = new();
        ActingProcessRunner runner = new(ActingProcessRunner.Printing(ScriptedStream.Ended(Bytes("old\n"))), ActingProcessRunner.Printing(output));
        await using Session session = Run(runner, new FzfReadSettings { ChunkSize = 1 }, clock);
        session.Source.Start(Command("list"));
        Assert.AreEqual("replace old", await session.NextAsync());
        Assert.AreEqual("end", await session.NextAsync());

        session.Source.Reload(Command("again"));
        await output.WhenReadsHaveWaitedAsync(1);
        Assert.IsFalse(session.Source.Updates.TryPeek(out _), "Nothing changes before the first new record.");

        output.Deliver(Bytes("new1\n"));
        Assert.AreEqual("replace new1", await session.NextAsync());
        output.Deliver(Bytes("new2\n"));
        Assert.AreEqual("add new2", await session.NextAsync());
        output.End();
        Assert.AreEqual("end", await session.NextAsync());
    }

    [TestMethod]
    public async Task Reload_CommandPrintingNothing_EmptiesTheListAtItsEnd()
    {
        ScriptedProcessRunner runner = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0));
        await using Session session = Run(runner, Lines);

        session.Source.Reload(Command("true"));

        Assert.AreEqual("replace end", await session.NextAsync());
    }

    [TestMethod]
    public async Task ReloadSync_KeepsOldItemsUntilTheCommandEnds()
    {
        ScriptedStream output = new();
        ActingProcessRunner runner = new(ActingProcessRunner.Printing(output));
        await using Session session = Run(runner, new FzfReadSettings { ChunkSize = 1 });

        session.Source.ReloadSync(Command("again"));
        output.Deliver(Bytes("new1\n"));
        await output.WhenReadsHaveWaitedAsync(1);
        output.Deliver(Bytes("new2\n"));
        Assert.IsFalse(session.Source.Updates.TryPeek(out _), "Nothing changes before the command ends.");
        output.End();

        Assert.AreEqual("replace new1|new2 end", await session.NextAsync());
    }

    [TestMethod]
    public async Task Reload_WhileOneRuns_CancelsItWithoutAnEnd()
    {
        ScriptedProcessRunner scripted = new ScriptedProcessRunner().RespondUntilCancelled().Respond(FzfProcessResult.Exited(0, "second\n"));
        ObservedProcessRunner runner = new(scripted);
        await using Session session = Run(runner, Lines);
        session.Source.Reload(Command("first"));
        await runner.WhenStartedAsync(1);

        session.Source.Reload(Command("second"));

        Assert.AreEqual("replace second", await session.NextAsync());
        Assert.AreEqual("end", await session.NextAsync());
    }

    [TestMethod]
    public async Task Reload_WhileOneThatPrintedRuns_ReplacesWhatItPrinted()
    {
        // Measured: after reload(echo first; sleep 9), reload(sleep 1; echo second) keeps "first" for a second.
        ScriptedStream first = new();
        ActingProcessRunner runner = new(ActingProcessRunner.Printing(first), ActingProcessRunner.Printing(ScriptedStream.Ended(Bytes("second\n"))));
        await using Session session = Run(runner, new FzfReadSettings { ChunkSize = 1 });
        session.Source.Reload(Command("first"));
        first.Deliver(Bytes("first\n"));
        Assert.AreEqual("replace first", await session.NextAsync());

        session.Source.Reload(Command("second"));

        Assert.AreEqual("replace second", await session.NextAsync());
        Assert.AreEqual("end", await session.NextAsync());
    }

    [TestMethod]
    public async Task Reload_CancelledRunReturningBeforeItsReader_WaitsForTheReader()
    {
        ScriptedStream first = new();
        TaskCompletionSource firstGone = new(TaskCreationOptions.RunContinuationsAsynchronously);
        ActingProcessRunner runner = new(
            async (request, cancellationToken) =>
            {
                _ = request.StandardOutputReader!(first, CancellationToken.None);
                Task cancelled = Task.Delay(Timeout.Infinite, cancellationToken);
                await cancelled.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                firstGone.SetResult();
                throw new OperationCanceledException(cancellationToken);
            },
            ActingProcessRunner.Printing(ScriptedStream.Ended(Bytes("second\n"))));
        await using Session session = Run(runner, new FzfReadSettings { ChunkSize = 1 });
        session.Source.Reload(Command("first"));
        await first.WhenReadsHaveWaitedAsync(1);

        session.Source.Reload(Command("second"));
        await firstGone.Task;
        first.Deliver(Bytes("late\n"));
        first.End();

        Assert.AreEqual("replace late", await session.NextAsync());
        Assert.AreEqual("replace second", await session.NextAsync());
    }

    [TestMethod]
    public async Task Reload_CancelledRunThatExitedAnyway_ReportsNoEnd()
    {
        ActingProcessRunner acting = new(
            async (_, cancellationToken) =>
            {
                Task cancelled = Task.Delay(Timeout.Infinite, cancellationToken);
                await cancelled.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                return FzfProcessResult.Exited(0);
            },
            ActingProcessRunner.Printing(ScriptedStream.Ended(Bytes("second\n"))));
        ObservedProcessRunner runner = new(acting);
        await using Session session = Run(runner, Lines);
        session.Source.Reload(Command("first"));
        await runner.WhenStartedAsync(1);

        session.Source.Reload(Command("second"));

        Assert.AreEqual("replace second", await session.NextAsync());
    }

    [TestMethod]
    public async Task Reload_SeveralWaiting_RunsOnlyTheLast()
    {
        ScriptedProcessRunner runner = new();
        FzfCommandSource source = new(runner, Shell, Lines, new ManualTimeProvider());
        using DisposalProbe skippedFiles = new();
        source.Reload(Command("skipped", skippedFiles));
        source.Reload(Command("skipped too"));
        source.Reload(Command("last"));

        await using Session session = new(source, TestContext.CancellationToken);
        await session.NextAsync();

        Assert.AreEqual("last", runner.Requests.Single().CommandLine.Arguments[^1]);
        Assert.AreEqual(1, skippedFiles.Disposals);
    }

    [TestMethod]
    public async Task Reload_CommandFailing_KeepsWhatItPrintedAndNamesTheCommand()
    {
        // Measured: reload(echo part; exit 3) shows "part"; reload(exit 3) shows "[Command failed: exit 3]".
        ScriptedProcessRunner runner = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(3, "part\n"));
        await using Session session = Run(runner, Lines);

        session.Source.Reload(Command("echo part; exit 3"));

        Assert.AreEqual("replace part", await session.NextAsync());
        Assert.AreEqual("end failed: echo part; exit 3", await session.NextAsync());
    }

    [TestMethod]
    public async Task ReloadSync_ShellThatCannotStart_EmptiesTheListAndNamesTheCommand()
    {
        ScriptedProcessRunner runner = new ScriptedProcessRunner().Respond(FzfProcessResult.NotStarted("no such shell"));
        await using Session session = Run(runner, Lines);

        session.Source.ReloadSync(Command("list"));

        Assert.AreEqual("replace end failed: list", await session.NextAsync());
    }

    [TestMethod]
    public async Task RunAsync_CancelledWhileACommandRuns_EndsNormallyAndDeletesTemporaryFiles()
    {
        ObservedProcessRunner runner = new(new ScriptedProcessRunner().RespondUntilCancelled());
        using DisposalProbe files = new();
        FzfCommandSource source = new(runner, Shell, Lines, new ManualTimeProvider());
        using CancellationTokenSource quit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        Task running = source.RunAsync(quit.Token);
        source.Reload(Command("endless", files));
        await runner.WhenStartedAsync(1);

        await quit.CancelAsync();
        await running;

        Assert.IsFalse(await source.Updates.WaitToReadAsync(TestContext.CancellationToken));
        Assert.AreEqual(1, files.Disposals);
    }

    [TestMethod]
    public async Task RunAsync_CancelledWhileIdle_EndsNormally()
    {
        FzfCommandSource source = new(new ScriptedProcessRunner(), Shell, Lines, new ManualTimeProvider());
        using CancellationTokenSource quit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        Task running = source.RunAsync(quit.Token);

        await quit.CancelAsync();
        await running;

        Assert.IsFalse(await source.Updates.WaitToReadAsync(TestContext.CancellationToken));
    }

    [TestMethod]
    public async Task RunAsync_Cancelled_NeverRunsWaitingOrLaterCommandsButDeletesTheirFiles()
    {
        ScriptedProcessRunner runner = new();
        using DisposalProbe waitingFiles = new();
        using DisposalProbe laterFiles = new();
        FzfCommandSource source = new(runner, Shell, Lines, new ManualTimeProvider());
        source.Reload(Command("waiting", waitingFiles));

        await source.RunAsync(new CancellationToken(canceled: true));
        source.Reload(Command("later", laterFiles));

        Assert.IsEmpty(runner.Requests);
        Assert.AreEqual(1, waitingFiles.Disposals);
        Assert.AreEqual(1, laterFiles.Disposals);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RunAsync_RunnerFailing_FailsUpdatesToo(bool withCancellationNobodyAskedFor)
    {
        Exception failure = withCancellationNobodyAskedFor ? new OperationCanceledException() : new IOException("broken pipe");
        FzfCommandSource source = new(new ActingProcessRunner((_, _) => Task.FromException<FzfProcessResult>(failure)), Shell, Lines, new ManualTimeProvider());
        source.Start(Command("list"));

        Exception thrown = await Assert.ThrowsAsync<Exception>(() => source.RunAsync(TestContext.CancellationToken));
        Exception reported = await Assert.ThrowsAsync<Exception>(() => source.Updates.Completion);

        Assert.AreSame(failure, thrown);
        Assert.AreEqual(failure.GetType(), withCancellationNobodyAskedFor ? reported.GetType().BaseType : reported.GetType());
    }

    private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);

    private static FzfSourceCommand Command(string text, IDisposable? temporaryFiles = null) => new(text, [], temporaryFiles);

    private Session Run(IFzfProcessRunner runner, FzfReadSettings settings, TimeProvider? clock = null) =>
        new(new FzfCommandSource(runner, Shell, settings, clock ?? new ManualTimeProvider()), TestContext.CancellationToken);

    /// <summary>Runs a source until disposed and describes its updates.</summary>
    private sealed class Session : IAsyncDisposable
    {
        private readonly CancellationTokenSource quit;
        private readonly CancellationToken testCancelled;
        private readonly Task running;

        public Session(FzfCommandSource source, CancellationToken testCancelled)
        {
            this.testCancelled = testCancelled;
            quit = CancellationTokenSource.CreateLinkedTokenSource(testCancelled);
            Source = source;
            running = source.RunAsync(quit.Token);
        }

        public FzfCommandSource Source { get; }

        /// <summary>The next update: <c>replace</c> or <c>add</c>, its records, then <c>end</c> and any failed command.</summary>
        public async Task<string> NextAsync()
        {
            FzfCandidateUpdate update = await Source.Updates.ReadAsync(testCancelled);
            List<string> words = [];
            if (update.ReplacesItems || update.Chunks.Count > 0)
            {
                words.Add(update.ReplacesItems ? "replace" : "add");
            }

            if (update.Chunks.Count > 0)
            {
                words.Add(string.Join('|', update.Chunks.SelectMany(chunk => chunk).Select(Encoding.UTF8.GetString)));
            }

            if (update.EndsCommand)
            {
                words.Add(update.FailedCommand is null ? "end" : "end failed: " + update.FailedCommand);
            }

            return string.Join(' ', words);
        }

        public async ValueTask DisposeAsync()
        {
            await quit.CancelAsync();
            await running;
            quit.Dispose();
        }
    }
}
