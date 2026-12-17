using System.Text;

namespace Snip.Fd.Exec;

/// <summary>
/// The most an <c>--exec-batch</c> command line may cost, and the split of the results' paths into
/// batches whose command lines each stay within it, as fd 10.5.2 splits them (ADR-0025). An argument
/// costs its UTF-8 bytes plus <see cref="ArgumentOverhead"/>; the program counts as an argument.
/// </summary>
public sealed class BatchCommandLineLimit
{
    /// <summary>What each argument costs beyond its own bytes: its terminator and a pointer to it.</summary>
    public const int ArgumentOverhead = 9;

    /// <summary>The most a command line may cost on Windows, measured against fd 10.5.2.</summary>
    public const int WindowsLimit = 8191;

    /// <summary>The most a command line may cost on Linux and macOS: well under either system's ARG_MAX.</summary>
    public const int UnixLimit = 131072;

    /// <summary>Creates a limit.</summary>
    /// <param name="limit">The most a command line may cost; at least 1.</param>
    public BatchCommandLineLimit(int limit)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        Limit = limit;
    }

    /// <summary>The most a command line may cost.</summary>
    public int Limit { get; }

    /// <summary>The limit for Windows when <paramref name="isWindows"/> is true, otherwise for Linux and macOS.</summary>
    /// <param name="isWindows">Whether the commands run on Windows.</param>
    /// <returns>The limit.</returns>
    public static BatchCommandLineLimit ForPlatform(bool isWindows) => new(isWindows ? WindowsLimit : UnixLimit);

    /// <summary>What a command line costs: each argument's UTF-8 bytes plus <see cref="ArgumentOverhead"/>.</summary>
    /// <param name="commandLine">The program, then its arguments.</param>
    /// <returns>The cost.</returns>
    public static int CostOf(IReadOnlyList<string> commandLine)
    {
        ArgumentNullException.ThrowIfNull(commandLine);
        return commandLine.Sum(argument => Encoding.UTF8.GetByteCount(argument) + ArgumentOverhead);
    }

    /// <summary>
    /// Splits <paramref name="paths"/>, in order, into batches of at most <paramref name="batchSize"/>
    /// paths (no count limit when 0) whose expanded command lines all stay within <see cref="Limit"/>.
    /// A path that alone passes the limit still gets a batch of its own. No paths, no batches.
    /// </summary>
    /// <param name="commands">The <c>--exec-batch</c> commands every batch runs.</param>
    /// <param name="paths">The results' paths.</param>
    /// <param name="batchSize">fd's <c>--batch-size</c>: the most paths per batch, 0 for no limit.</param>
    /// <param name="expander">Expands each placeholder.</param>
    /// <returns>The batches, in order.</returns>
    public IEnumerable<IReadOnlyList<string>> SplitIntoBatches(
        IReadOnlyList<FdCommandTemplate> commands,
        IEnumerable<string> paths,
        int batchSize,
        FdPlaceholderExpander expander)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentOutOfRangeException.ThrowIfNegative(batchSize);
        ArgumentNullException.ThrowIfNull(expander);
        return SplitIntoBatchesIterator(commands, paths, batchSize == 0 ? int.MaxValue : batchSize, expander);
    }

    private IEnumerable<IReadOnlyList<string>> SplitIntoBatchesIterator(
        IReadOnlyList<FdCommandTemplate> commands,
        IEnumerable<string> paths,
        int maximumPaths,
        FdPlaceholderExpander expander)
    {
        int[] fixedCosts = CostsFor(commands, [], expander);
        int[] costs = [.. fixedCosts];
        List<string> batch = [];
        foreach (string path in paths)
        {
            int[] pathCosts = PathCosts(commands, path, fixedCosts, expander);
            if (ClosesBatch(batch.Count, maximumPaths, costs, pathCosts))
            {
                yield return batch;
                batch = [];
                costs = [.. fixedCosts];
            }

            batch.Add(path);
            AddInto(costs, pathCosts);
        }

        if (batch.Count > 0)
        {
            yield return batch;
        }
    }

    private static int[] CostsFor(IReadOnlyList<FdCommandTemplate> commands, IReadOnlyList<string> paths, FdPlaceholderExpander expander) =>
        [.. commands.Select(command => CostOf(command.ExpandForBatch(paths, expander)))];

    // What one path adds to each command's line: its line with only that path, less its line with none.
    private static int[] PathCosts(IReadOnlyList<FdCommandTemplate> commands, string path, int[] fixedCosts, FdPlaceholderExpander expander) =>
        [.. CostsFor(commands, [path], expander).Select((cost, index) => cost - fixedCosts[index])];

    private static void AddInto(int[] costs, int[] pathCosts)
    {
        for (int index = 0; index < costs.Length; index++)
        {
            costs[index] += pathCosts[index];
        }
    }

    // A batch with paths in it closes when it is full or when the next path would take any command past the limit.
    private bool ClosesBatch(int count, int maximumPaths, int[] costs, int[] pathCosts) =>
        count > 0 && (count == maximumPaths || costs.Zip(pathCosts, (cost, pathCost) => cost + pathCost).Any(total => total > Limit));
}
