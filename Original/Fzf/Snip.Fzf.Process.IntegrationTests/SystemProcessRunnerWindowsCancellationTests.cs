using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using ChildProcess = System.Diagnostics.Process;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// Cancels real commands on Windows and looks at what goes on running, which is what the pinned fzf 0.76.0 leaves running
/// (ADR-0514). The shell is Windows PowerShell, which starts one program and prints its process ID; every process a test
/// looks at or kills is that one or the shell. A test sends <c>CTRL_BREAK</c> only to a group that its own shell leads.
/// </summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
[TestCategory("Integration")]
public sealed class SystemProcessRunnerWindowsCancellationTests
{
    // A program that CTRL_BREAK ends, and one that handles it and goes on. Both end by themselves after about two minutes.
    private const string EndsOnBreak = "waitfor.exe', '/t 120 SnipFzfCancellationTestSIGNAL";
    private const string GoesOnAfterBreak = "ping.exe', '-n 120 127.0.0.1";

    // SIGNAL becomes a name of each run's own: waitfor refuses a name that another waitfor is waiting for.
    private const string IdsMark = "process-ids:";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(40);

    public required TestContext TestContext { get; init; }

    [TestMethod]
    [TestCategory("Integration")]
    [DataRow(true)]
    [DataRow(false)]
    public async Task RunAsync_CancelledWhileTheShellRuns_EndsWhatItStartedOnlyWhenTheShellLeadsAGroup(bool newProcessGroup)
    {
        SkipWithoutAConsole(newProcessGroup);
        await using RunningCommand command = await RunningCommand.StartAsync(EndsOnBreak, shellExits: false, newProcessGroup, TestContext.CancellationToken);

        await command.CancelAsync();

        await command.Shell.WaitForExitAsync(TestContext.CancellationToken).WaitAsync(Timeout, TestContext.CancellationToken);
        await AssertEndsOnlyWhenAsync(newProcessGroup, command.Started);
    }

    [TestMethod]
    [TestCategory("Integration")]
    [DataRow(true)]
    [DataRow(false)]
    public async Task RunAsync_CancelledAfterTheShellExited_EndsWhatItStartedOnlyWhenTheShellLedAGroup(bool newProcessGroup)
    {
        SkipWithoutAConsole(newProcessGroup);
        await using RunningCommand command = await RunningCommand.StartAsync(EndsOnBreak, shellExits: true, newProcessGroup, TestContext.CancellationToken);
        await command.Shell.WaitForExitAsync(TestContext.CancellationToken).WaitAsync(Timeout, TestContext.CancellationToken);
        Assert.IsFalse(command.Started.HasExited);

        await command.CancelAsync();

        await AssertEndsOnlyWhenAsync(newProcessGroup, command.Started);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task RunAsync_Cancelled_LeavesAProgramThatHandlesTheBreakAsFzfDoes()
    {
        SkipWithoutAConsole(newProcessGroup: true);
        await using RunningCommand command = await RunningCommand.StartAsync(GoesOnAfterBreak, shellExits: true, newProcessGroup: true, TestContext.CancellationToken);
        await command.Shell.WaitForExitAsync(TestContext.CancellationToken).WaitAsync(Timeout, TestContext.CancellationToken);

        await command.CancelAsync();

        await AssertEndsOnlyWhenAsync(isExpectedToEnd: false, command.Started);
    }

    [TestMethod]
    [TestCategory("Integration")]
    [DoNotParallelize]
    public async Task RunAsync_CancelledWhenNothingIsLeftInTheShellsGroup_SendsNoBreakToThisProcess()
    {
        int breaks = 0;
        using PosixSignalRegistration registration = PosixSignalRegistration.Create(PosixSignal.SIGQUIT, context =>
        {
            context.Cancel = true;
            Interlocked.Increment(ref breaks);
        });
        using CancellationTokenSource cancellation = new();
        TaskCompletionSource outputEnded = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FzfProcessRequest request = new(new FzfCommandLine("cmd", [], "/s/c \"exit 0\"", NewProcessGroup: true))
        {
            StandardOutput = FzfOutputMode.Stream,
            StandardOutputReader = async (output, cancellationToken) =>
            {
                await output.CopyToAsync(Stream.Null, cancellationToken);
                outputEnded.SetResult();
                await Task.Delay(System.Threading.Timeout.Infinite, cancellationToken);
            },
        };

        Task run = new SystemProcessRunner().RunAsync(request, cancellation.Token);
        await outputEnded.Task.WaitAsync(Timeout, TestContext.CancellationToken);
        await Task.Delay(500, TestContext.CancellationToken);
        await cancellation.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(() => run.WaitAsync(Timeout, CancellationToken.None));
        await Task.Delay(500, TestContext.CancellationToken);

        Assert.AreEqual(0, breaks);
    }

    // Without a console no event can be sent, and then only the shell is killed, as by fzf.
    private static void SkipWithoutAConsole(bool newProcessGroup)
    {
        if (newProcessGroup && GetConsoleProcessList(new uint[1], 1) == 0)
        {
            Assert.Inconclusive("This process has no console, so no CTRL_BREAK can be sent.");
        }
    }

    private async Task AssertEndsOnlyWhenAsync(bool isExpectedToEnd, ChildProcess process)
    {
        if (isExpectedToEnd)
        {
            await process.WaitForExitAsync(TestContext.CancellationToken).WaitAsync(Timeout, TestContext.CancellationToken);
            return;
        }

        // Time for a kill or an event to reach it, had one been sent.
        await Task.Delay(1000, TestContext.CancellationToken);
        Assert.IsFalse(process.HasExited);
    }

    [DllImport("kernel32", ExactSpelling = true)]
    private static extern uint GetConsoleProcessList([Out] uint[] processIds, uint count);

    /// <summary>A command whose shell has started one program; disposing it cancels the command and ends both.</summary>
    private sealed class RunningCommand : IAsyncDisposable
    {
        private readonly CancellationTokenSource cancellation = new();
        private ChildProcess? shell;
        private ChildProcess? started;

        private RunningCommand(string script, bool newProcessGroup, TaskCompletionSource<string> printed) =>
            Run = new SystemProcessRunner().RunAsync(
                new FzfProcessRequest(new FzfCommandLine("powershell", ["-NoProfile", "-Command", script], null, newProcessGroup))
                {
                    StandardOutput = FzfOutputMode.Stream,
                    StandardOutputReader = async (output, cancellationToken) =>
                    {
                        using StreamReader reader = new(output);
                        // A program that writes to the same output may write before the shell does.
                        while (await reader.ReadLineAsync(cancellationToken) is string line)
                        {
                            if (line.IndexOf(IdsMark, StringComparison.Ordinal) is int at and >= 0)
                            {
                                printed.TrySetResult(line[(at + IdsMark.Length)..]);
                            }
                        }
                    },
                },
                cancellation.Token);

        public Task<FzfProcessResult> Run { get; }

        public ChildProcess Shell => shell!;

        public ChildProcess Started => started!;

        public static async Task<RunningCommand> StartAsync(string program, bool shellExits, bool newProcessGroup, CancellationToken cancellationToken)
        {
            // The program is started with the shell's own streams, so it holds the command's output open. The shell waits for it
            // to have started before it prints and goes on: a program still starting can miss a CTRL_BREAK or be ended by one it
            // would handle, and was seen to end when its shell exited at once. A shell that is to exit does so only once the test
            // holds both processes: an exited process cannot be opened by its ID.
            string releaseName = $"SnipFzfCancellationTest{Guid.NewGuid():N}";
            using EventWaitHandle release = new(initialState: false, EventResetMode.ManualReset, releaseName);
            string script = $"$start = New-Object Diagnostics.ProcessStartInfo('{program.Replace("SIGNAL", Guid.NewGuid().ToString("N"), StringComparison.Ordinal)}'); $start.UseShellExecute = $false; "
                + $"$release = [Threading.EventWaitHandle]::OpenExisting('{releaseName}'); "
                + $"$child = [Diagnostics.Process]::Start($start); Start-Sleep -Seconds 2; [Console]::Out.WriteLine(\"{IdsMark}$PID $($child.Id)\"); "
                + (shellExits ? $"[void]$release.WaitOne({(int)Timeout.TotalMilliseconds})" : "$child.WaitForExit()");
            TaskCompletionSource<string> printed = new(TaskCreationOptions.RunContinuationsAsynchronously);
            RunningCommand running = new(script, newProcessGroup, printed);
            try
            {
                string[] ids = (await printed.Task.WaitAsync(Timeout, cancellationToken)).Split(' ');
                running.shell = Hold(int.Parse(ids[0], CultureInfo.InvariantCulture));
                running.started = Hold(int.Parse(ids[1], CultureInfo.InvariantCulture));
                release.Set();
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
            await Assert.ThrowsAsync<OperationCanceledException>(() => Run.WaitAsync(Timeout, CancellationToken.None));
        }

        public async ValueTask DisposeAsync()
        {
            await cancellation.CancelAsync();
            await ((Task)Run).WaitAsync(Timeout).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            cancellation.Dispose();
            End(shell);
            End(started);
        }

        // The handle taken here keeps the ID from any other process, so ending it later ends this process or nothing.
        private static ChildProcess Hold(int processId)
        {
            ChildProcess process = ChildProcess.GetProcessById(processId);
            _ = process.SafeHandle;
            return process;
        }

        private static void End(ChildProcess? process)
        {
            if (process is null)
            {
                return;
            }

            if (!process.HasExited)
            {
                process.Kill();
            }

            process.Dispose();
        }
    }
}
