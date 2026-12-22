using Snip.Fzf.Actions.Selection;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Runs one finder from its first read to its last line of output: one queue, one step at a time, a drawing after each batch.</summary>
/// <param name="session">The finder's state.</param>
internal sealed class FzfFinderLoop(FzfFinderSession session)
{
    /// <summary>Runs the finder.</summary>
    /// <param name="cancellationToken">Interrupts the finder: exit code 130.</param>
    /// <returns>The exit code.</returns>
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        using FzfFinderStart start = new(session);
        using FzfFinderDrawer drawer = new(session);
        session.Rounds.Start = start;
        Task receiving = session.Search.ReceiveAsync(session.Rounds.ShowResultsAsync);
        Task running = RunUntilEndAsync(start, drawer, cancellationToken);

        // Whatever ended it, the terminal is given back and the parts stop before a failure is thrown on.
        await running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        Task restoring = RestoreTerminalAsync();
        await restoring.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await StopPartsAsync();
        await restoring;

        await session.Search.StopAsync();
        await receiving;
        await running;

        int exitCode = await session.Ending.FinishAsync();
        foreach (FzfFinderPart part in session.Request.Parts)
        {
            await part.EndAsync(exitCode);
        }

        return exitCode;
    }

    private async Task RestoreTerminalAsync()
    {
        await session.Reader.StopAsync();
        await session.Screen.EndAsync();
    }

    private async ValueTask StopPartsAsync()
    {
        foreach (FzfFinderPart part in session.Request.Parts)
        {
            await part.StopAsync();
        }
    }

    private async ValueTask<IFzfCandidateSource> FirstCandidatesAsync(CancellationToken cancellationToken)
    {
        foreach (FzfFinderPart part in session.Request.Parts)
        {
            if (await part.FirstCandidatesAsync(cancellationToken) is { } candidates)
            {
                return candidates;
            }
        }

        return session.Request.Candidates;
    }

    private async Task RunUntilEndAsync(FzfFinderStart start, FzfFinderDrawer drawer, CancellationToken cancellationToken)
    {
        try
        {
            session.Feed.SwitchTo(await FirstCandidatesAsync(cancellationToken));
            if (start.IsAtOnce)
            {
                await start.ShowAsync(cancellationToken);
            }

            await drawer.DrawAsync(cancellationToken);
            while (!session.Ending.IsRequested)
            {
                await session.Work.RunWaitingAsync(() => session.Ending.IsRequested, cancellationToken);
                await drawer.DrawAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            session.Ending.RequestExit(FzfExitRequest.Abort);
        }
    }
}
