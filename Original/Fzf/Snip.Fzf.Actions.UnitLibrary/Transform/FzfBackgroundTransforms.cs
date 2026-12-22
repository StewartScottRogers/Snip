using System.Threading.Channels;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// The commands of the <c>bg-transform*</c> actions, translated from <c>captureAsync</c> and <c>dispatchAsync</c> in fzf
/// 0.76.0's <c>src/terminal.go</c> (MIT). The finder provides one in the <see cref="FzfActionContext"/>, calls
/// <see cref="StartQueued"/> after every round of actions, and gives each entry of <see cref="Finished"/> to
/// <see cref="ApplyAsync"/> as a round of its own. All but the commands themselves runs on the finder's loop.
/// </summary>
/// <param name="runner">Runs the commands.</param>
public sealed class FzfBackgroundTransforms(IFzfProcessRunner runner)
{
    /// <summary>How many background commands run at once.</summary>
    public const int MaximumRunning = 30;

    /// <summary>How many commands of one action (the same name and text) run at once; of those waiting only the last is kept.</summary>
    public const int MaximumRunningPerAction = 3;

    private readonly SemaphoreSlim running = new(MaximumRunning);
    private readonly Dictionary<(string Name, string? Argument), SemaphoreSlim> runningPerAction = [];
    private readonly Dictionary<(string Name, string? Argument), List<QueuedTransform>> queued = [];
    private readonly Channel<FzfFinishedTransform> finished = Channel.CreateUnbounded<FzfFinishedTransform>();
    private volatile CancellationTokenSource killing = new();
    private long generation;

    /// <summary>Gets the transforms whose commands have ended, in the order they ended.</summary>
    public ChannelReader<FzfFinishedTransform> Finished => finished.Reader;

    /// <summary>
    /// Starts the queued commands. When an action already has <see cref="MaximumRunningPerAction"/> running, its last
    /// queued command waits for a later call and those before it are dropped (measured: six presses of a slow
    /// <c>bg-transform-prompt</c> run the first three, then only the latest as each ends).
    /// </summary>
    public void StartQueued()
    {
        foreach ((string Name, string? Argument) action in queued.Keys.ToArray())
        {
            queued.Remove(action, out List<QueuedTransform>? waiting);
            SemaphoreSlim slots = SlotsOf(action);
            int started = 0;
            while (started < waiting!.Count && slots.Wait(0))
            {
                QueuedTransform transform = waiting[started++];
                _ = Task.Run(() => RunAsync(transform, slots));
            }

            if (started < waiting.Count)
            {
                waiting[started..^1].ForEach(dropped => dropped.Command.Dispose());
                queued[action] = [waiting[^1]];
            }
        }
    }

    /// <summary>Puts a finished transform's output to its target, unless <c>bg-cancel</c> ran after it was queued.</summary>
    /// <param name="transform">The transform, from <see cref="Finished"/>.</param>
    /// <param name="cancellationToken">Cancels an action the output runs.</param>
    /// <returns><see cref="FzfActionResult.Stop"/> when the output's actions ended the finder.</returns>
    public ValueTask<FzfActionResult> ApplyAsync(FzfFinishedTransform transform, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transform);
        return transform.Generation == generation ? transform.Apply(cancellationToken) : ValueTask.FromResult(FzfActionResult.Continue);
    }

    /// <summary>
    /// Kills the running commands and ignores the output of every transform queued so far; the finder also calls it when
    /// it ends. As in fzf, a command that is only queued still runs.
    /// </summary>
    public void Cancel()
    {
        generation++;
        CancellationTokenSource killed = killing;
        killing = new CancellationTokenSource();
        killed.Cancel();
    }

    /// <summary>Queues a command for the next <see cref="StartQueued"/>.</summary>
    /// <param name="action">The action as bound.</param>
    /// <param name="command">Its command, disposed once it has run or is dropped.</param>
    /// <param name="apply">Puts the output to its target.</param>
    internal void Queue(FzfBoundAction action, FzfTransformCommand command, Func<string, CancellationToken, ValueTask<FzfActionResult>> apply)
    {
        (string Name, string? Argument) key = (action.Name, action.Argument);
        if (!queued.TryGetValue(key, out List<QueuedTransform>? waiting))
        {
            queued[key] = waiting = [];
        }

        waiting.Add(new QueuedTransform(command, generation, apply));
    }

    private SemaphoreSlim SlotsOf((string Name, string? Argument) action)
    {
        if (!runningPerAction.TryGetValue(action, out SemaphoreSlim? slots))
        {
            runningPerAction[action] = slots = new SemaphoreSlim(MaximumRunningPerAction);
        }

        return slots;
    }

    // The slots are free before the result is announced, so the round it causes can start the command that waits.
    private async Task RunAsync(QueuedTransform transform, SemaphoreSlim slots)
    {
        await running.WaitAsync().ConfigureAwait(false);
        string output = string.Empty;
        try
        {
            using FzfTransformCommand command = transform.Command;
            output = await command.RunAsync(runner, killing.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // bg-cancel killed it, and its result is ignored.
        }
        finally
        {
            running.Release();
            slots.Release();
            finished.Writer.TryWrite(new FzfFinishedTransform(transform.Generation, cancellationToken => transform.Apply(output, cancellationToken)));
        }
    }

    private sealed record QueuedTransform(FzfTransformCommand Command, long Generation, Func<string, CancellationToken, ValueTask<FzfActionResult>> Apply);
}
