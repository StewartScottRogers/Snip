using System.Threading.Channels;
using Snip.Fzf.Source.Commands;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Where the finder's candidates come from: standard input, a command, or the directory walker.</summary>
public interface IFzfCandidateSource
{
    /// <summary>Gets the changes to the candidates, in order, each applied as a whole.</summary>
    ChannelReader<FzfCandidateUpdate> Updates { get; }

    /// <summary>Produces the updates; the finder calls it once and does not wait for it when it ends.</summary>
    /// <param name="cancellationToken">Cancelled when the finder ends or another source replaces this one.</param>
    /// <returns>A task that ends when there are no more updates.</returns>
    Task RunAsync(CancellationToken cancellationToken);
}
