using System.IO.Pipelines;
using System.Text;
using System.Threading.Channels;
using Snip.Fzf.Options.Typed.Walker;
using Snip.Fzf.Source.Commands;
using Snip.Fzf.Source.Reading;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fzf.Source.Walking;

/// <summary>
/// Lists the files and directories under <c>--walker-root</c> as fzf's candidates when standard input is a terminal and
/// <c>FZF_DEFAULT_COMMAND</c> is unset, translated from fzf 0.76.0's <c>Reader.readFiles</c> (<c>src/reader.go</c>).
/// </summary>
/// <remarks>
/// Paths arrive in the order the walk finds them, which differs from run to run, as fzf's does; within one directory
/// files come first, by name. Directories that cannot be read are passed over in silence.
/// </remarks>
/// <param name="walker">What is walked, listed and skipped.</param>
/// <param name="settings">
/// How the paths are cut into chunks, and whether they are held until the walk ends (<c>--sync</c>). The delimiter does not
/// matter: each path is one record, even with a newline in it.
/// </param>
/// <param name="system">The file system walked.</param>
/// <param name="timeProvider">The clock that times how long a path waits for its chunk.</param>
public sealed class FzfWalkerSource(FzfWalkerSettings walker, FzfReadSettings settings, FzfWalkerSystem system, TimeProvider timeProvider)
{
    private readonly FzfWalkerSettings walker = walker ?? throw new ArgumentNullException(nameof(walker));
    private readonly FzfReadSettings settings = settings ?? throw new ArgumentNullException(nameof(settings));
    private readonly FzfWalkerSystem system = system ?? throw new ArgumentNullException(nameof(system));
    private readonly TimeProvider timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    private readonly Channel<FzfCandidateUpdate> updates = Channel.CreateUnbounded<FzfCandidateUpdate>();
    private readonly Lock writing = new();

    /// <summary>
    /// Gets the changes to the finder's items, in order; the last has <see cref="FzfCandidateUpdate.EndsCommand"/>. It
    /// completes when <see cref="RunAsync"/> ends, with the failure when it failed.
    /// </summary>
    public ChannelReader<FzfCandidateUpdate> Updates => updates.Reader;

    /// <summary>Walks the roots, one after the other, to the end or until cancelled. Call it once.</summary>
    /// <param name="cancellationToken">
    /// Stops the walk and ends this run normally, without a last update, as when the finder quits or a <c>reload</c>
    /// replaces the items.
    /// </param>
    /// <returns>A task that completes when the walk has ended.</returns>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            await PublishPathsAsync(cancellationToken).ConfigureAwait(false);
            updates.Writer.TryComplete();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            updates.Writer.TryComplete();
        }
        catch (Exception failure)
        {
            updates.Writer.TryComplete(failure);
            throw;
        }
    }

    // The paths go through a pipe as records that end at NUL, the one character no path holds, so chunks, the publish
    // interval and --sync work exactly as they do for a command's output.
    private async Task PublishPathsAsync(CancellationToken cancellationToken)
    {
        Pipe paths = new(new PipeOptions(pauseWriterThreshold: 0));
        FzfCommandOutput output = new(updates.Writer, settings with { Delimiter = 0, TrimsCarriageReturn = false }, timeProvider);
        await Task.WhenAll(
            WalkRootsAsync(paths.Writer, cancellationToken),
            output.ReadAsync(paths.Reader.AsStream(), cancellationToken)).ConfigureAwait(false);
        output.WriteEnd(failedCommand: null);
    }

    private async Task WalkRootsAsync(PipeWriter paths, CancellationToken cancellationToken)
    {
        try
        {
            await WalkRootsAsync(path => Write(paths, path), cancellationToken).ConfigureAwait(false);
            paths.Complete();
        }
        catch (Exception failure)
        {
            paths.Complete(failure);
            throw;
        }
    }

    private async Task WalkRootsAsync(Action<string> list, CancellationToken cancellationToken)
    {
        WalkOptions options = new() { Ignore = null, FollowLinks = walker.Follow };
        DirectoryWalker directories = new(options, new FzfWalkerFileSystem(system.FileSystem, system.IsJunction), new DiskIgnoreFileSystem());
        FzfWalkerPaths paths = new(system.OnWindows, system.UsesForwardSlashes);
        FzfSkippedDirectories skipped = new(walker, paths, system.OnWindows);

        // An empty root (--walker-root=) does not exist either, and so ends the walk.
        foreach (string root in walker.Roots.Select(paths.CleanRoot).TakeWhile(root => root.Length > 0))
        {
            FzfWalkerVisitor visitor = new(walker, paths, skipped, system, root, list);
            await directories.WalkAsync([root], system.WorkingDirectory, visitor, cancellationToken).ConfigureAwait(false);
            if (!visitor.FoundRoot)
            {
                return;
            }
        }
    }

    // Called from several threads at once. The pipe has no size limit, so writing never waits.
    private void Write(PipeWriter paths, string path)
    {
        byte[] record = Encoding.UTF8.GetBytes(path + '\0');
        lock (writing)
        {
            _ = paths.WriteAsync(record, CancellationToken.None).AsTask();
        }
    }
}
