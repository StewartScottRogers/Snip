using Snip.Ignore;

namespace Snip.Walk;

/// <summary>Walks directory trees and shows a visitor what it finds.</summary>
/// <param name="options">What to visit, and in what order.</param>
/// <param name="fileSystem">Where to walk.</param>
/// <param name="ignoreFileSystem">Where to read ignore files.</param>
public sealed class DirectoryWalker(WalkOptions options, IWalkFileSystem fileSystem, IIgnoreFileSystem ignoreFileSystem)
{
    /// <summary>
    /// Walks every tree under <paramref name="roots"/>. Problems with single paths go to the visitor and do not end the
    /// walk. A root may be a file, and one reached twice is walked twice.
    /// </summary>
    /// <param name="roots">The search roots, as the user gave them. An empty one is the working directory, and adds nothing to the paths.</param>
    /// <param name="workingDirectory">The full path relative roots start from.</param>
    /// <param name="visitor">Receives the entries and problems.</param>
    /// <param name="cancellation">Stops the walk.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellation"/> was cancelled.</exception>
    public async Task WalkAsync(IReadOnlyList<string> roots, string workingDirectory, IWalkVisitor visitor, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(workingDirectory);
        ArgumentNullException.ThrowIfNull(visitor);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.ThreadCount);
        WalkSteps steps = new(options, fileSystem, ignoreFileSystem, workingDirectory, visitor, cancellation);
        IEnumerable<WalkCandidate> candidates = roots.Select(root => new WalkCandidate(root, null, null));
        await (options.NameOrder is null
            ? new ParallelWalk(steps, options.ThreadCount).RunAsync(candidates)
            : Task.Run(() => OrderedWalk.Run(steps, candidates), CancellationToken.None)).ConfigureAwait(false);
        cancellation.ThrowIfCancellationRequested();
    }
}
