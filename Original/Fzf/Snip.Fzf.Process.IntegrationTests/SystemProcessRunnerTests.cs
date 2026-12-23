using System.Diagnostics;
using System.Globalization;
using System.Text;
using ChildProcess = System.Diagnostics.Process;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// Runs real shells on Linux and macOS. Every process a test looks at or kills is one it started, by the ID the shell printed.
/// </summary>
[TestClass]
[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
[TestCategory("Integration")]
public sealed class SystemProcessRunnerTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    public required TestContext TestContext { get; init; }

    [TestMethod]
    [TestCategory("Integration")]
    [DataRow(true)]
    [DataRow(false)]
    public async Task RunAsync_CancelledWhileTheShellRuns_KillsItsBackgroundChild(bool newProcessGroup)
    {
        await using RunningCommand command = await RunningCommand.StartAsync("sleep 985 & echo $$ $!; sleep 985", newProcessGroup, TestContext.CancellationToken);
        Assert.IsTrue(IsRunning(command.Shell));
        Assert.IsTrue(IsRunning(command.Background));

        await command.CancelAsync();

        await WaitUntilGoneAsync(command.Shell);
        await WaitUntilEndedAsync(command.Background);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task RunAsync_CancelledAfterTheShellExited_KillsItsBackgroundChild()
    {
        await using RunningCommand command = await RunningCommand.StartAsync("sleep 985 & echo $$ $!", newProcessGroup: true, TestContext.CancellationToken);
        await WaitUntilEndedAsync(command.Shell);
        Assert.IsTrue(IsRunning(command.Background));

        await command.CancelAsync();

        await WaitUntilGoneAsync(command.Shell);
        await WaitUntilEndedAsync(command.Background);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task RunAsync_Cancelled_LeavesAChildThatMovedToItsOwnGroupAsFzfDoes()
    {
        await using RunningCommand command = await RunningCommand.StartAsync("set -m; sleep 985 & echo $$ $!; sleep 985", newProcessGroup: true, TestContext.CancellationToken, "bash");

        await command.CancelAsync();

        await WaitUntilGoneAsync(command.Shell);
        Assert.IsTrue(IsRunning(command.Background));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task RunAsync_CancelledAfterTheCommandCompleted_LeavesWhatItLeftInTheBackground()
    {
        await using RunningCommand command = await RunningCommand.StartAsync("sleep 985 >/dev/null 2>&1 & echo $$ $!", newProcessGroup: true, TestContext.CancellationToken);
        FzfProcessResult result = await command.Run.WaitAsync(Timeout, TestContext.CancellationToken);

        await command.CancelAsync();

        Assert.AreEqual(0, result.ExitCode);
        await WaitUntilGoneAsync(command.Shell);
        Assert.IsTrue(IsRunning(command.Background));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task RunAsync_CancelledAsTheCommandExits_NeverKillsAnotherProcess()
    {
        using ChildProcess bystander = ChildProcess.Start("sleep", "985");
        try
        {
            for (int round = 0; round < 60; round++)
            {
                using CancellationTokenSource cancellation = new();
                Task<FzfProcessResult> run = new SystemProcessRunner().RunAsync(RequestFor("exit 0", newProcessGroup: true), cancellation.Token);
                await Task.Delay(round % 6, TestContext.CancellationToken);
                await cancellation.CancelAsync();
                await ((Task)run).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

                Assert.IsTrue(run.IsCanceled || run.Result.ExitCode == 0);
            }

            Assert.IsFalse(bystander.HasExited);
        }
        finally
        {
            bystander.Kill();
        }
    }

    [TestMethod]
    [TestCategory("Integration")]
    [DataRow("exit 3", 3)]
    [DataRow("kill -9 $$", 137)]
    [DataRow("kill -PIPE $$; exit 0", 141)]
    public async Task RunAsync_OwnGroup_ReturnsTheExitCode(string command, int expected)
    {
        FzfProcessResult result = await new SystemProcessRunner().RunAsync(RequestFor(command, newProcessGroup: true), TestContext.CancellationToken);

        Assert.AreEqual(expected, result.ExitCode);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task RunAsync_OwnGroup_PassesInputVariablesAndBothOutputs()
    {
        FzfProcessRequest request = RequestFor("cat; printf %s \"$SNIP_TEST\" >&2", newProcessGroup: true) with
        {
            StandardInputMode = FzfInputMode.Bytes,
            StandardInput = Encoding.UTF8.GetBytes(new string('é', 100_000)),
            Environment = [new("SNIP_TEST", "a=ü b")],
        };

        FzfProcessResult result = await new SystemProcessRunner().RunAsync(request, TestContext.CancellationToken);

        Assert.AreEqual(new string('é', 100_000), Encoding.UTF8.GetString(result.StandardOutput.Span));
        Assert.AreEqual("a=ü b", Encoding.UTF8.GetString(result.StandardError.Span));
    }

    [TestMethod]
    [TestCategory("Integration")]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Linux)]
    public async Task RunAsync_OwnGroupManyTimes_LeavesNoFileOpen()
    {
        FzfProcessRequest request = RequestFor("echo x", newProcessGroup: true);
        _ = await new SystemProcessRunner().RunAsync(request, TestContext.CancellationToken);
        int before = Directory.GetFileSystemEntries("/proc/self/fd").Length;

        for (int round = 0; round < 50; round++)
        {
            _ = await new SystemProcessRunner().RunAsync(request, TestContext.CancellationToken);
        }

        Assert.IsLessThan(before + 25, Directory.GetFileSystemEntries("/proc/self/fd").Length);
    }

    private static FzfProcessRequest RequestFor(string command, bool newProcessGroup, string shell = "sh") => new(new FzfCommandLine(shell, ["-c", command], null, newProcessGroup));

    private static bool IsRunning(int processId) => StateOf(processId) is char state && state != 'Z';

    // The process's state letter ('Z': exited and not reaped), or null when there is no such process.
    private static char? StateOf(int processId)
    {
        if (OperatingSystem.IsLinux())
        {
            try
            {
                string status = File.ReadAllText($"/proc/{processId}/stat");
                return status[status.LastIndexOf(')') + 2];
            }
            catch (IOException)
            {
                return null;
            }
        }

        using ChildProcess list = ChildProcess.Start(new ProcessStartInfo("/bin/ps", ["-o", "stat=", "-p", processId.ToString(CultureInfo.InvariantCulture)]) { RedirectStandardOutput = true })!;
        string text = list.StandardOutput.ReadToEnd().Trim();
        return text.Length == 0 ? null : text[0];
    }

    // An orphan stays unreaped for ever where process 1 reaps nothing, as in a container, so exited is enough.
    private static Task WaitUntilEndedAsync(int processId) => WaitUntilAsync(() => !IsRunning(processId), $"process {processId} still runs");

    private static Task WaitUntilGoneAsync(int processId) => WaitUntilAsync(() => StateOf(processId) is null, $"process {processId} is not reaped");

    private static async Task WaitUntilAsync(Func<bool> isTrue, string failure)
    {
        Stopwatch waited = Stopwatch.StartNew();
        while (!isTrue())
        {
            Assert.IsLessThan(Timeout, waited.Elapsed, failure);
            await Task.Delay(20);
        }
    }

    /// <summary>A command that has printed its shell's process ID and its background child's; disposing it ends both.</summary>
    private sealed class RunningCommand : IAsyncDisposable
    {
        private readonly CancellationTokenSource cancellation = new();
        private DateTime? backgroundStart;

        private RunningCommand(string command, bool newProcessGroup, string shell, TaskCompletionSource<string> printed) =>
            Run = new SystemProcessRunner().RunAsync(
                RequestFor(command, newProcessGroup, shell) with
                {
                    StandardOutput = FzfOutputMode.Stream,
                    StandardOutputReader = async (output, cancellationToken) =>
                    {
                        using StreamReader reader = new(output);
                        printed.TrySetResult(await reader.ReadLineAsync(cancellationToken) ?? string.Empty);
                        _ = await reader.ReadToEndAsync(cancellationToken);
                    },
                },
                cancellation.Token);

        public Task<FzfProcessResult> Run { get; }

        public int Shell { get; private set; }

        public int Background { get; private set; }

        public static async Task<RunningCommand> StartAsync(string command, bool newProcessGroup, CancellationToken cancellationToken, string shell = "sh")
        {
            TaskCompletionSource<string> printed = new(TaskCreationOptions.RunContinuationsAsynchronously);
            RunningCommand running = new(command, newProcessGroup, shell, printed);
            try
            {
                string[] ids = (await printed.Task.WaitAsync(Timeout, cancellationToken)).Split(' ');
                running.Shell = int.Parse(ids[0], CultureInfo.InvariantCulture);
                running.Background = int.Parse(ids[1], CultureInfo.InvariantCulture);
                using ChildProcess background = ChildProcess.GetProcessById(running.Background);
                running.backgroundStart = background.StartTime;
                return running;
            }
            catch
            {
                await running.DisposeAsync();
                throw;
            }
        }

        public async Task CancelAsync()
        {
            await cancellation.CancelAsync();
            await ((Task)Run).WaitAsync(Timeout).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            Assert.IsTrue(Run.IsCompleted);
        }

        public async ValueTask DisposeAsync()
        {
            await CancelAsync();
            cancellation.Dispose();

            // An ended child's ID may be another program's by now, so only the process that started when the child did is killed.
            if (backgroundStart is not null && IsRunning(Background))
            {
                using ChildProcess background = ChildProcess.GetProcessById(Background);
                if (background.StartTime == backgroundStart)
                {
                    background.Kill();
                }
            }
        }
    }
}
