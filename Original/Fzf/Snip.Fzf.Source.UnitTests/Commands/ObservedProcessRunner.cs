using Snip.Fzf.Process.Running;
using Snip.Fzf.Source.Reading;

namespace Snip.Fzf.Source.Commands;

/// <summary>Hands every request to <paramref name="inner"/> and lets a test wait until a number of them have started.</summary>
internal sealed class ObservedProcessRunner(IFzfProcessRunner inner) : IFzfProcessRunner
{
    private readonly CountedSignal started = new();

    public Task WhenStartedAsync(int count) => started.WhenReachedAsync(count);

    public Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken)
    {
        Task<FzfProcessResult> running = inner.RunAsync(request, cancellationToken);
        started.Increment();
        return running;
    }
}
