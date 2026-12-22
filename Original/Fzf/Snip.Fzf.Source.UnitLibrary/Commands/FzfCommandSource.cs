using System.Threading.Channels;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Source.Reading;

namespace Snip.Fzf.Source.Commands;

/// <summary>
/// Reads fzf's candidates from shell commands - <c>FZF_DEFAULT_COMMAND</c>, <c>reload</c> and <c>reload-sync</c> -
/// translated from fzf 0.76.0's <c>Reader.readFromCommand</c> (<c>src/reader.go</c>) and the reload handling of
/// <c>Run</c> (<c>src/core.go</c>).
/// </summary>
/// <remarks>
/// One command runs at a time. A new one cancels the running one, whose records already in <see cref="Updates"/> stay
/// until the new command replaces them, and starts once the old one has gone; of several asked for meanwhile, only the
/// last runs. The commands read nothing and their standard error is thrown away, as fzf's do.
/// </remarks>
/// <param name="runner">Runs the commands.</param>
/// <param name="shell">The shell they run through.</param>
/// <param name="settings">
/// How their output is cut into records and chunks. <see cref="FzfReadSettings.HoldsUntilEnd"/> (<c>--sync</c>) applies to
/// <see cref="Start"/> only.
/// </param>
/// <param name="timeProvider">The clock that times how long a record waits for its chunk.</param>
public sealed class FzfCommandSource(IFzfProcessRunner runner, FzfShell shell, FzfReadSettings settings, TimeProvider timeProvider)
{
    private readonly IFzfProcessRunner runner = runner ?? throw new ArgumentNullException(nameof(runner));
    private readonly FzfShell shell = shell ?? throw new ArgumentNullException(nameof(shell));
    private readonly FzfReadSettings settings = settings ?? throw new ArgumentNullException(nameof(settings));
    private readonly TimeProvider timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    private readonly Channel<FzfCandidateUpdate> updates = Channel.CreateUnbounded<FzfCandidateUpdate>();

    // Room for one command, the newest: fzf's nextCommand.
    private readonly Channel<RequestedCommand> requests = Channel.CreateBounded<RequestedCommand>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest },
        DeleteTemporaryFiles);

    /// <summary>
    /// Gets the changes to the finder's items, in order. It completes when <see cref="RunAsync"/> ends, with the failure
    /// when it failed.
    /// </summary>
    public ChannelReader<FzfCandidateUpdate> Updates => updates.Reader;

    /// <summary>
    /// Runs the finder's first command, such as <c>FZF_DEFAULT_COMMAND</c>: its records are shown as they arrive, or all
    /// at its end under <c>--sync</c>.
    /// </summary>
    /// <param name="command">The command.</param>
    public void Start(FzfSourceCommand command) => Request(command, settings.HoldsUntilEnd);

    /// <summary>
    /// Runs a <c>reload</c>: the old items stay until the command's first record arrives, or until it ends without one.
    /// </summary>
    /// <param name="command">The command.</param>
    public void Reload(FzfSourceCommand command) => Request(command, holdsUntilEnd: false);

    /// <summary>Runs a <c>reload-sync</c>: the old items stay until the command ends.</summary>
    /// <param name="command">The command.</param>
    public void ReloadSync(FzfSourceCommand command) => Request(command, holdsUntilEnd: true);

    /// <summary>
    /// Runs the commands asked for, before or after this call, until cancelled. Call it once. A command asked for after it
    /// has ended never runs.
    /// </summary>
    /// <param name="cancellationToken">Kills the running command and ends this run normally, as when the finder quits.</param>
    /// <returns>A task that completes when cancelled and the running command has gone.</returns>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await RunNextCommandAsync(cancellationToken).ConfigureAwait(false);
            }

            updates.Writer.TryComplete();
        }
        catch (Exception failure)
        {
            updates.Writer.TryComplete(failure);
            throw;
        }
        finally
        {
            requests.Writer.TryComplete();
            while (requests.Reader.TryRead(out RequestedCommand? neverRun))
            {
                DeleteTemporaryFiles(neverRun);
            }
        }
    }

    private static void DeleteTemporaryFiles(RequestedCommand request) => request.Command.TemporaryFiles?.Dispose();

    private void Request(FzfSourceCommand command, bool holdsUntilEnd)
    {
        ArgumentNullException.ThrowIfNull(command);
        RequestedCommand request = new(command, holdsUntilEnd);
        if (!requests.Writer.TryWrite(request))
        {
            DeleteTemporaryFiles(request);
        }
    }

    private async Task RunNextCommandAsync(CancellationToken cancellationToken)
    {
        await WhenRequestedAsync(cancellationToken).ConfigureAwait(false);
        if (!requests.Reader.TryRead(out RequestedCommand? request))
        {
            return;
        }

        using CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task running = RunCommandAsync(request, stop.Token);
        Task nextRequested = WhenRequestedAsync(cancellationToken);
        if (await Task.WhenAny(running, nextRequested).ConfigureAwait(false) == nextRequested)
        {
            await stop.CancelAsync().ConfigureAwait(false);
        }

        await running.ConfigureAwait(false);
    }

    // Completes when a command waits to run, or on cancellation, without throwing.
    private async Task WhenRequestedAsync(CancellationToken cancellationToken)
    {
        Task requested = requests.Reader.WaitToReadAsync(cancellationToken).AsTask();
        await requested.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private async Task RunCommandAsync(RequestedCommand request, CancellationToken cancellationToken)
    {
        FzfCommandOutput output = new(updates.Writer, settings with { HoldsUntilEnd = request.HoldsUntilEnd }, timeProvider);
        Task reading = Task.CompletedTask;
        FzfProcessRequest process = new(shell.CommandLineFor(request.Command.Text, ownProcessGroup: true))
        {
            Environment = request.Command.Environment,
            StandardOutput = FzfOutputMode.Stream,
            StandardOutputReader = (stream, token) => reading = output.ReadAsync(stream, token),
            StandardError = FzfOutputMode.Discard,
        };
        Task<FzfProcessResult> running = runner.RunAsync(process, cancellationToken);
        await ((Task)running).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        // A cancelled run can return before its reader has, whose records must not follow the next command's.
        await reading.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        DeleteTemporaryFiles(request);
        if (cancellationToken.IsCancellationRequested)
        {
            // Replaced by a newer command, or the finder quit: fzf reports neither an end nor a failure.
            return;
        }

        FzfProcessResult result = await running.ConfigureAwait(false);
        output.WriteEnd(result.Succeeded ? null : request.Command.Text);
    }

    private sealed record RequestedCommand(FzfSourceCommand Command, bool HoldsUntilEnd);
}
