using Snip.Fzf.Actions.Preview;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Preview;

/// <summary>
/// One run of a preview command, with fzf 0.76.0's timing (<c>src/constants.go</c>, <c>src/terminal.go</c>, MIT): the
/// output so far is shown every 100 ms from the second tick after there is any, <c>Loading ..</c> after 500 ms without
/// any, and all of it at the end. Everything but the child process runs on the finder's loop.
/// </summary>
internal sealed class FzfPreviewRun
{
    /// <summary>fzf's <c>previewChunkDelay</c>.</summary>
    private static readonly TimeSpan ShowInterval = TimeSpan.FromMilliseconds(100);

    /// <summary>fzf's <c>previewDelayed</c>.</summary>
    private static readonly TimeSpan LoadingDelay = TimeSpan.FromMilliseconds(500);

    /// <summary>fzf's <c>previewCancelWait</c>: what a cancelled command that has shown nothing gets to end by itself.</summary>
    private static readonly TimeSpan CancelGrace = TimeSpan.FromMilliseconds(500);

    private readonly FzfFinderSession session;
    private readonly FzfPreviewPane pane;
    private readonly long commandVersion;
    private readonly FzfPreviewRequest request;
    private readonly IReadOnlyList<KeyValuePair<string, string>> environment;
    private readonly FzfShell unresolvedShell;
    private readonly FzfPreviewLines lines;
    private readonly string[] spinner;
    private readonly FzfFinderTimer showing;
    private readonly FzfFinderTimer loading;
    private readonly FzfFinderTimer grace;
    private readonly CancellationTokenSource kill = new();
    private Task child = Task.CompletedTask;
    private Task killing = Task.CompletedTask;
    private long version;
    private int? offset;
    private int spinnerStep = -1;
    private bool isShown;
    private bool isCancelled;

    /// <summary>Creates a run that has not started.</summary>
    /// <param name="session">The finder's state.</param>
    /// <param name="pane">Shows the output.</param>
    /// <param name="version">The command's number.</param>
    /// <param name="request">The command, which this disposes when it has ended.</param>
    /// <param name="environment">The variables the command gets.</param>
    public FzfPreviewRun(FzfFinderSession session, FzfPreviewPane pane, long version, FzfPreviewRequest request, IReadOnlyList<KeyValuePair<string, string>> environment)
    {
        this.session = session;
        this.pane = pane;
        this.version = commandVersion = version;
        this.request = request;
        this.environment = environment;
        unresolvedShell = session.Services.Get<FzfShell>();
        offset = request.ScrollOffset;
        lines = new FzfPreviewLines(pane.Settings.Tabstop);
        spinner = pane.Settings.Unicode ? ["⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏"] : ["-", "\\", "|", "/"];
        showing = TimerFor(ShowSoFar);
        loading = TimerFor(() => pane.ShowLoading(commandVersion));
        grace = TimerFor(Kill);
    }

    /// <summary>Starts the command.</summary>
    /// <param name="onEnded">The step the loop runs when the command has ended and its output is shown.</param>
    public void Start(Func<ValueTask> onEnded)
    {
        showing.StartRepeating(ShowInterval);
        loading.StartOnce(LoadingDelay);
        child = Task.Run(() => RunChildAsync(onEnded));
    }

    /// <summary>Cancels the command: at once when some of its output is shown, otherwise after half a second in which it may still end by itself. Cancelling again changes nothing.</summary>
    public void Cancel()
    {
        if (isCancelled)
        {
            return;
        }

        isCancelled = true;
        loading.Stop();
        if (isShown)
        {
            Kill();
        }
        else
        {
            grace.StartOnce(CancelGrace);
        }
    }

    /// <summary>Kills the command if it still runs, and waits until it does not.</summary>
    /// <returns>A task that ends when the command has.</returns>
    public async Task StopAsync()
    {
        Kill();
        await killing.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await child;
        Release();
    }

    private FzfFinderTimer TimerFor(Action onElapsed) => new(session.Work, session.Request.TimeProvider, _ =>
    {
        onElapsed();
        return ValueTask.CompletedTask;
    });

    // Away from the loop, since finding a process's children takes a while.
    private void Kill() => killing = kill.CancelAsync();

    private async Task RunChildAsync(Func<ValueTask> onEnded)
    {
        string? failure = null;
        try
        {
            IFzfProcessRunner processes = session.Request.ProcessRunner;
            FzfShell shell = await unresolvedShell.WithWindowsProgramPathAsync(processes, kill.Token);
            session.Work.Post(_ =>
            {
                // Looked up once for every command.
                session.Services.Provide(shell);
                return ValueTask.CompletedTask;
            });
            FzfProcessResult result = await processes.RunAsync(
                new FzfProcessRequest(shell.CommandLineFor(request.Command.Command, ownProcessGroup: true))
                {
                    Environment = environment,
                    StandardOutput = FzfOutputMode.Stream,
                    StandardOutputReader = new FzfPreviewLineReader(HandOverAsync).ReadAsync,
                    StandardError = FzfOutputMode.MergeIntoStandardOutput,
                },
                kill.Token);
            failure = result.StartFailure is string reason ? FzfPreviewStartFailure.TextOf(shell, reason) : null;
        }
        catch (OperationCanceledException) when (kill.IsCancellationRequested)
        {
            // Killed: what it printed is shown.
        }
        catch (Exception exception)
        {
            session.Work.PostFailure(exception);
        }

        session.Work.Post(_ => End(failure, onEnded));
    }

    private Task HandOverAsync(IReadOnlyList<string> printed)
    {
        TaskCompletionSource taken = new(TaskCreationOptions.RunContinuationsAsynchronously);
        session.Work.Post(_ =>
        {
            foreach (string line in printed)
            {
                Take(line);
            }

            taken.SetResult();
            return ValueTask.CompletedTask;
        });
        return taken.Task;
    }

    private void Take(string line)
    {
        if (lines.Add(line))
        {
            // Another version, so that a cleared preview starts from its top again.
            version--;
            offset = 0;
        }
    }

    private void ShowSoFar()
    {
        if (lines.Shown.Count == 0 || lines.Shown.Count < request.ScrollOffset)
        {
            return;
        }

        if (spinnerStep >= 0)
        {
            pane.Show(new FzfPreviewOutput(version, lines.Shown, offset, spinner[spinnerStep % spinner.Length]));
            isShown = true;
            offset = null;
        }

        spinnerStep++;
    }

    private ValueTask End(string? failure, Func<ValueTask> onEnded)
    {
        Release();
        pane.Show(failure is null
            ? new FzfPreviewOutput(version, lines.Shown, offset, string.Empty)
            : new FzfPreviewOutput(version, new[] { failure }, 0, string.Empty));
        return onEnded();
    }

    private void Release()
    {
        foreach (FzfFinderTimer timer in new[] { showing, loading, grace })
        {
            // Stopped too: a tick already queued must not show the output after its end.
            timer.Stop();
            timer.Dispose();
        }

        request.Command.Dispose();
    }
}
