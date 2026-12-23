using System.Threading.Channels;
using Snip.Fzf.Source.Commands;
using Snip.Fzf.Source.Reading;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// Candidates read from a stream, such as standard input. A read that fails with an <see cref="IOException"/> ends the
/// input, as in fzf; any other failure, or cancellation, completes <see cref="Updates"/> with it.
/// </summary>
/// <param name="source">The stream's reader, not yet started.</param>
public sealed class FzfStreamCandidates(FzfStreamSource source) : IFzfCandidateSource
{
    private readonly FzfStreamSource source = source ?? throw new ArgumentNullException(nameof(source));
    private readonly Channel<FzfCandidateUpdate> updates = Channel.CreateUnbounded<FzfCandidateUpdate>();

    /// <inheritdoc/>
    public ChannelReader<FzfCandidateUpdate> Updates => updates.Reader;

    /// <inheritdoc/>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        Task reading = source.ReadToEndAsync(cancellationToken);
        try
        {
            await foreach (IReadOnlyList<byte[]> chunk in source.Chunks.ReadAllAsync(cancellationToken))
            {
                updates.Writer.TryWrite(new FzfCandidateUpdate([chunk], ReplacesItems: false, EndsCommand: false, FailedCommand: null));
            }
        }
        catch (IOException)
        {
            // What was read before the failure stays listed, and the input counts as ended.
        }
        catch (Exception failure)
        {
            updates.Writer.TryComplete(failure);
            throw;
        }

        await reading.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        updates.Writer.TryWrite(new FzfCandidateUpdate([], ReplacesItems: false, EndsCommand: true, FailedCommand: null));
        updates.Writer.TryComplete();
    }
}
