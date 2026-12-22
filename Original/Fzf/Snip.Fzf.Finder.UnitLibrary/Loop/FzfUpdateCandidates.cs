using System.Threading.Channels;
using Snip.Fzf.Source.Commands;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Candidates from a source that already gives updates: <see cref="FzfCommandSource"/> or <c>FzfWalkerSource</c>.</summary>
/// <param name="updates">The source's <c>Updates</c>.</param>
/// <param name="run">The source's <c>RunAsync</c>.</param>
public sealed class FzfUpdateCandidates(ChannelReader<FzfCandidateUpdate> updates, Func<CancellationToken, Task> run) : IFzfCandidateSource
{
    private readonly Func<CancellationToken, Task> run = run ?? throw new ArgumentNullException(nameof(run));

    /// <inheritdoc/>
    public ChannelReader<FzfCandidateUpdate> Updates { get; } = updates ?? throw new ArgumentNullException(nameof(updates));

    /// <inheritdoc/>
    public Task RunAsync(CancellationToken cancellationToken) => run(cancellationToken);
}
