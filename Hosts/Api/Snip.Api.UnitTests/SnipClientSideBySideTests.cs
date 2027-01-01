using Snip.Command.Abstractions;
using Snip.Composition;
using Snip.SideEffects;
using Snip.UserSettings;

namespace Snip.Api;

/// <summary>A run has a thread of its own, and runs side by side do not see each other's state (ADR-0588).</summary>
[TestClass]
public sealed class SnipClientSideBySideTests
{
    private const int Rounds = 5;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    private DirectoryInfo directory = null!;

    public required TestContext TestContext { get; init; }

    [TestInitialize]
    public void CreateFixture() => directory = Directory.CreateTempSubdirectory("snip-api-side-by-side-");

    [TestCleanup]
    public void DeleteFixture() => directory.Delete(recursive: true);

    [TestMethod]
    [Timeout(120_000)]
    public async Task RunAsync_WhileTheCommandStillRuns_ReturnsAnUnfinishedTaskAndKeepsTheArgumentsItWasGiven()
    {
        using ManualResetEventSlim release = new();
        SnipClient client = new([new GateReportingCommand()])
        {
            ReadPipedText = text => release.Wait(Patience) ? new StringReader(text) : throw new TimeoutException(),
        };
        List<string> arguments = ["report", "given"];

        Task<SnipResult> running = client.RunAsync(arguments, "input", TestContext.CancellationToken);
        bool finishedEarly = running.IsCompleted;
        arguments[1] = "changed";
        release.Set();

        Assert.IsFalse(finishedEarly);
        Assert.AreEqual("given refusing=False ignoring=False", (await running).StandardOutput);
    }

    [TestMethod]
    [Timeout(120_000)]
    public async Task RunAsync_CancelledWhileTheCommandRuns_EndsTheUnfinishedTaskWithOperationCanceledException()
    {
        using CancellationTokenSource cancelling = new();
        using ManualResetEventSlim release = new();
        SnipClient client = new([new GateReportingCommand()])
        {
            ReadPipedText = text => release.Wait(Patience) ? new StringReader(text) : throw new TimeoutException(),
        };

        Task<SnipResult> running = client.RunAsync(["report", "given"], "input", cancelling.Token);
        await cancelling.CancelAsync();
        release.Set();

        await Assert.ThrowsAsync<OperationCanceledException>(() => running);
    }

    [TestMethod]
    [Timeout(300_000)]
    public async Task RunAsync_EveryCommandAtOnce_GivesEachTheResultItGivesAlone()
    {
        string rows = Path.Join(directory.FullName, "rows.csv");
        await File.WriteAllTextAsync(rows, "a,b\nTODO,2\n", TestContext.CancellationToken);
        await File.WriteAllTextAsync(Path.Join(directory.FullName, "copy.txt"), "a,b\nTODO,2\n", TestContext.CancellationToken);
        string config = Path.Join(directory.FullName, "gdu.yaml");
        await File.WriteAllTextAsync(config, string.Empty, TestContext.CancellationToken);
        string name = $"SNIP_TEST_{Guid.NewGuid():N}";
        (string[] Arguments, string? StandardInput)[] calls =
        [
            (["find", "-e", "csv", ".", directory.FullName], null),
            (["search", "--no-filename", "TODO", rows], null),
            (["fuzzy", "-f", "ab"], "xx\nab\ncab\n"),
            (["duplicates", "-r", directory.FullName], null),
            (["disk", "-npa", "--no-prefix", "--config-file", config, directory.FullName], null),
            (["list", "-1", "--color=never", directory.FullName], null),
            (["view", "--no-config", "--color=never", rows], null),
            (["csv", "csvcut", "-c", "2"], "a,b\n1,2\n"),
            (["json", "-c", ".a"], "{\"a\":[1,2]}"),
            (["json", "-n", $"env.{name}"], null),
            (["data", "-n", "put", $"end{{ENV[\"{name}\"] = \"first\"; print ENV[\"{name}\"]}}"], null),
            (["data", "-n", "put", $"end{{ENV[\"{name}\"] = \"second\"; print ENV[\"{name}\"]}}"], null),
            (["data", "-n", "put", $"end{{print ENV[\"{name}\"]}}"], null),
            (["data", "-n", "--ofmt", "%.3f", "put", "end{print 0.1 + 0.2}"], null),
            (["data", "-n", "put", "end{print 0.1 + 0.2}"], null),
            (["data", "-C", "-n", "--ojson", "put", "end{print {\"a\": 1}}"], null),
            (["data", "-n", "--ojson", "put", "end{print {\"a\": 1}}"], null),
            (["search", "("], string.Empty),
        ];
        SnipClient alone = SnipClients.CreateDefault();
        List<SnipResult> expected = [];
        foreach ((string[] arguments, string? standardInput) in calls)
        {
            expected.Add(await alone.RunAsync(arguments, standardInput, TestContext.CancellationToken));
        }

        using Barrier allStarted = new(calls.Length);
        SnipClient together = new([.. CommandCatalogue.All.Select(command => new MeetingCommand(command, allStarted))]);

        for (int round = 0; round < Rounds; round++)
        {
            SnipResult[] results = await Task.WhenAll(calls.Select(call => together.RunAsync(call.Arguments, call.StandardInput, TestContext.CancellationToken)));

            for (int index = 0; index < calls.Length; index++)
            {
                Assert.AreEqual(expected[index], results[index], string.Join(' ', calls[index].Arguments));
            }
        }
    }

    [TestMethod]
    [Timeout(120_000)]
    public async Task RunAsync_BesideRunsThatMayWrite_TheMcpServersCommandsStillWriteNothing()
    {
        const int Pairs = 8;
        using Barrier allStarted = new(2 * Pairs);
        SnipClient reading = new([.. CommandCatalogue.AllWithoutSideEffects.Select(command => new MeetingCommand(command, allStarted))]);
        SnipClient writing = new([.. CommandCatalogue.All.Select(command => new MeetingCommand(command, allStarted))]);
        List<Task<SnipResult>> refused = [];
        List<Task<SnipResult>> allowed = [];

        for (int pair = 0; pair < Pairs; pair++)
        {
            refused.Add(reading.RunAsync(Print($"refused-{pair}"), cancellationToken: TestContext.CancellationToken));
            allowed.Add(writing.RunAsync(Print($"allowed-{pair}"), cancellationToken: TestContext.CancellationToken));
        }

        SnipResult[] refusals = await Task.WhenAll(refused);
        SnipResult[] writes = await Task.WhenAll(allowed);

        Assert.IsTrue(Array.TrueForAll(refusals, result => result.ExitCode == 2), refusals[0].StandardError);
        Assert.IsTrue(Array.TrueForAll(writes, result => result.ExitCode == 0), writes[0].StandardError);
        CollectionAssert.AreEquivalent(
            Enumerable.Range(0, Pairs).Select(pair => $"allowed-{pair}").ToArray(),
            directory.GetFiles().Select(file => file.Name).ToArray());

        string[] Print(string file) =>
            ["data", "-n", "put", $"end{{print > \"{Path.Join(directory.FullName, file).Replace('\\', '/')}\", \"a\"}}"];
    }

    [TestMethod]
    [Timeout(120_000)]
    public async Task RunAsync_FromCallersWithDifferentGates_GivesEachRunItsCallersGatesEvenAfterTheyAreClosed()
    {
        using ManualResetEventSlim release = new();
        SnipClient client = new([new GateReportingCommand()])
        {
            ReadPipedText = text => release.Wait(Patience) ? new StringReader(text) : throw new TimeoutException(),
        };

        Task<SnipResult> guarded;
        using (SideEffectGate.StartRefusing())
        using (UserSettingsGate.StartIgnoring())
        {
            guarded = client.RunAsync(["report", "guarded"], "input", TestContext.CancellationToken);
        }

        Task<SnipResult> open = client.RunAsync(["report", "open"], "input", TestContext.CancellationToken);
        release.Set();

        Assert.AreEqual("guarded refusing=True ignoring=True", (await guarded).StandardOutput);
        Assert.AreEqual("open refusing=False ignoring=False", (await open).StandardOutput);
    }

    // Writes its argument and which gates are closed to it.
    private sealed class GateReportingCommand : ISnipCommand
    {
        public string Name => "report";

        public string Summary => Name;

        public UpstreamReference Upstream { get; } = new("none", new Uri("https://example.com/"));

        public int Run(SnipInvocation invocation)
        {
            invocation.Output.Write($"{invocation.Arguments[0]} refusing={SideEffectGate.IsRefusing} ignoring={UserSettingsGate.IsIgnoring}");
            return 0;
        }
    }

    // Runs a command only once every run it meets has started, so that the runs overlap.
    private sealed class MeetingCommand(ISnipCommand command, Barrier allStarted) : ISnipCommand
    {
        public string Name => command.Name;

        public string Summary => command.Summary;

        public UpstreamReference Upstream => command.Upstream;

        public int Run(SnipInvocation invocation) =>
            allStarted.SignalAndWait(Patience, invocation.Cancellation) ? command.Run(invocation) : throw new TimeoutException();
    }
}
