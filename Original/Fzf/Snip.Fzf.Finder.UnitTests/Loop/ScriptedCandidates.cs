using System.Text;
using System.Threading.Channels;
using Snip.Fzf.Source.Commands;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Candidates a test sends when it wants to.</summary>
internal sealed class ScriptedCandidates : IFzfCandidateSource
{
    private readonly Channel<FzfCandidateUpdate> updates = Channel.CreateUnbounded<FzfCandidateUpdate>();

    public ChannelReader<FzfCandidateUpdate> Updates => updates.Reader;

    /// <summary>Gets the token the finder ran the source with.</summary>
    public CancellationToken Stopped { get; private set; }

    /// <summary>Gets or sets what running the source throws.</summary>
    public Exception? Failure { get; set; }

    public Task RunAsync(CancellationToken cancellationToken)
    {
        Stopped = cancellationToken;
        return Failure is null ? Task.CompletedTask : Task.FromException(Failure);
    }

    /// <summary>Sends lines.</summary>
    public ScriptedCandidates Send(params string[] lines) => Send(new FzfCandidateUpdate([RecordsOf(lines)], false, false, null));

    /// <summary>Sends an update as it is.</summary>
    public ScriptedCandidates Send(FzfCandidateUpdate update)
    {
        updates.Writer.TryWrite(update);
        return this;
    }

    /// <summary>Tells the finder that every candidate has been sent.</summary>
    public ScriptedCandidates End()
    {
        Send(new FzfCandidateUpdate([], false, true, null));
        updates.Writer.TryComplete();
        return this;
    }

    public static IReadOnlyList<byte[]> RecordsOf(params string[] lines) => [.. lines.Select(Encoding.UTF8.GetBytes)];
}
