using System.Threading.Channels;
using Snip.Fzf.Source.Reading;

namespace Snip.Fzf.Source.Commands;

/// <summary>
/// Turns one command's standard output, or the paths of one walk, into <see cref="FzfCandidateUpdate"/>s: a chunk at a
/// time as they arrive, or all at once with its end under <see cref="FzfReadSettings.HoldsUntilEnd"/>.
/// </summary>
/// <param name="updates">Receives the updates.</param>
/// <param name="settings">How the output is cut into records and chunks, and whether it is held until the end.</param>
/// <param name="timeProvider">The clock that times how long a record waits for its chunk.</param>
internal sealed class FzfCommandOutput(ChannelWriter<FzfCandidateUpdate> updates, FzfReadSettings settings, TimeProvider timeProvider)
{
    private readonly List<IReadOnlyList<byte[]>> held = [];
    private bool hasWritten;

    /// <summary>Reads the output to its end.</summary>
    /// <param name="output">The command's standard output.</param>
    /// <param name="cancellationToken">Stops reading.</param>
    /// <returns>A task that completes when every record read is written or held.</returns>
    public Task ReadAsync(Stream output, CancellationToken cancellationToken)
    {
        FzfStreamSource source = new(output, settings, timeProvider);
        return Task.WhenAll(source.ReadToEndAsync(cancellationToken), TakeChunksAsync(source.Chunks));
    }

    /// <summary>Writes the command's last update, with whatever was held.</summary>
    /// <param name="failedCommand">The command's text when it failed, else <see langword="null"/>.</param>
    public void WriteEnd(string? failedCommand) => Write(held, endsCommand: true, failedCommand);

    private async Task TakeChunksAsync(ChannelReader<IReadOnlyList<byte[]>> chunks)
    {
        while (await chunks.WaitToReadAsync().ConfigureAwait(false))
        {
            while (chunks.TryRead(out IReadOnlyList<byte[]>? chunk))
            {
                Take(chunk);
            }
        }
    }

    private void Take(IReadOnlyList<byte[]> chunk)
    {
        if (settings.HoldsUntilEnd)
        {
            held.Add(chunk);
            return;
        }

        Write([chunk], endsCommand: false, failedCommand: null);
    }

    private void Write(IReadOnlyList<IReadOnlyList<byte[]>> chunks, bool endsCommand, string? failedCommand)
    {
        updates.TryWrite(new FzfCandidateUpdate(chunks, ReplacesItems: !hasWritten, endsCommand, failedCommand));
        hasWritten = true;
    }
}
