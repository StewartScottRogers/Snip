namespace Snip.Fd.Exec;

/// <summary>
/// Runs fd's <c>--exec</c> commands once per result and its <c>--exec-batch</c> commands once
/// per batch, and combines their outcomes into fd's exit code: 0 when every command exits 0,
/// 1 when any fails or cannot be run.
/// </summary>
public sealed class FdExecRunner
{
    /// <summary>fd's exit code when every command succeeded.</summary>
    public const int SuccessExitCode = 0;

    /// <summary>fd's exit code when any command failed or could not be run.</summary>
    public const int FailureExitCode = 1;

    private readonly IFdCommandLauncher launcher;
    private readonly FdPlaceholderExpander expander;
    private readonly TextWriter errors;
    private readonly BatchCommandLineLimit batchLimit;

    /// <summary>Creates a runner whose batches keep to this platform's command-line limit.</summary>
    /// <param name="launcher">Starts each command.</param>
    /// <param name="expander">Expands each placeholder.</param>
    /// <param name="errors">Where fd's <c>[fd error]</c> lines go; written to from several threads.</param>
    public FdExecRunner(IFdCommandLauncher launcher, FdPlaceholderExpander expander, TextWriter errors)
        : this(launcher, expander, errors, BatchCommandLineLimit.ForPlatform(OperatingSystem.IsWindows()))
    {
    }

    /// <summary>Creates a runner.</summary>
    /// <param name="launcher">Starts each command.</param>
    /// <param name="expander">Expands each placeholder.</param>
    /// <param name="errors">Where fd's <c>[fd error]</c> lines go; written to from several threads.</param>
    /// <param name="batchLimit">The most each <c>--exec-batch</c> command line may cost.</param>
    public FdExecRunner(IFdCommandLauncher launcher, FdPlaceholderExpander expander, TextWriter errors, BatchCommandLineLimit batchLimit)
    {
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(expander);
        ArgumentNullException.ThrowIfNull(errors);
        ArgumentNullException.ThrowIfNull(batchLimit);
        this.launcher = launcher;
        this.expander = expander;
        this.errors = TextWriter.Synchronized(errors);
        this.batchLimit = batchLimit;
    }

    /// <summary>
    /// Runs the commands for each path, up to <paramref name="threads"/> paths at once. For one
    /// path the commands run in order and stop at the first that fails.
    /// </summary>
    /// <param name="commands">The <c>--exec</c> commands, in the order given.</param>
    /// <param name="paths">The results' paths.</param>
    /// <param name="threads">How many paths run at once (fd's <c>--threads</c>); at least 1.</param>
    /// <param name="cancellationToken">Stops starting commands.</param>
    /// <returns>fd's exit code.</returns>
    public async Task<int> RunForEachResultAsync(
        IReadOnlyList<FdCommandTemplate> commands,
        IEnumerable<string> paths,
        int threads,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentOutOfRangeException.ThrowIfLessThan(threads, 1);
        int failures = 0;
        ParallelOptions options = new() { MaxDegreeOfParallelism = threads, CancellationToken = cancellationToken };
        await Parallel.ForEachAsync(paths, options, async (path, token) =>
        {
            if (!await RunInOrderUntilFailureAsync(commands, path, token).ConfigureAwait(false))
            {
                _ = Interlocked.Increment(ref failures);
            }
        }).ConfigureAwait(false);
        return failures == 0 ? SuccessExitCode : FailureExitCode;
    }

    /// <summary>
    /// Splits the paths into batches of at most <paramref name="batchSize"/> (no count limit when 0)
    /// whose command lines keep to the command-line limit and, for each batch in turn, runs every
    /// command once, even after one fails. No paths, no runs.
    /// </summary>
    /// <param name="commands">The <c>--exec-batch</c> commands, in the order given.</param>
    /// <param name="paths">The results' paths.</param>
    /// <param name="batchSize">fd's <c>--batch-size</c>: the most paths per run, 0 for no limit.</param>
    /// <param name="cancellationToken">Stops starting commands.</param>
    /// <returns>fd's exit code.</returns>
    public async Task<int> RunBatchesAsync(
        IReadOnlyList<FdCommandTemplate> commands,
        IReadOnlyList<string> paths,
        int batchSize,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentOutOfRangeException.ThrowIfNegative(batchSize);
        bool failed = false;
        foreach (IReadOnlyList<string> batch in batchLimit.SplitIntoBatches(commands, paths, batchSize, expander))
        {
            foreach (FdCommandTemplate command in commands)
            {
                bool succeeded = await RunAsync(command.ExpandForBatch(batch, expander), cancellationToken).ConfigureAwait(false);
                failed |= !succeeded;
            }
        }

        return failed ? FailureExitCode : SuccessExitCode;
    }

    private async Task<bool> RunInOrderUntilFailureAsync(
        IReadOnlyList<FdCommandTemplate> commands,
        string path,
        CancellationToken cancellationToken)
    {
        foreach (FdCommandTemplate command in commands)
        {
            if (!await RunAsync(command.ExpandFor(path, expander), cancellationToken).ConfigureAwait(false))
            {
                return false;
            }
        }

        return true;
    }

    private async Task<bool> RunAsync(IReadOnlyList<string> commandLine, CancellationToken cancellationToken)
    {
        FdCommandOutcome outcome = await launcher.LaunchAsync(commandLine, cancellationToken).ConfigureAwait(false);
        string? error = outcome.Kind switch
        {
            FdCommandOutcomeKind.ProgramNotFound => FdExecErrorMessages.CommandNotFound(commandLine[0]),
            FdCommandOutcomeKind.LaunchFailed => FdExecErrorMessages.ProblemWhileExecuting(outcome.ErrorMessage),
            _ => null,
        };
        if (error is not null)
        {
            await errors.WriteAsync((error + "\n").AsMemory(), cancellationToken).ConfigureAwait(false);
        }

        return outcome.Succeeded;
    }
}
