using Snip.Fzf.Actions.Commands;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Templates;
using Snip.Fzf.Source.Commands;
using Snip.Fzf.Source.Reading;

namespace Snip.Fzf.Finder.Execution;

/// <summary>
/// Reads the candidates from the commands of <c>reload</c> and <c>reload-sync</c>. A command starts at the end of its round, and
/// only once the one before, which it cancels, has gone. The last request of a round counts.
/// </summary>
/// <param name="session">The finder's state.</param>
/// <param name="commands">Tells the shell and the variables.</param>
internal sealed class FzfReloads(FzfFinderSession session, FzfShellCommands commands)
{
    private FzfReloadRequest? requested;
    private Task running = Task.CompletedTask;

    /// <summary>Opens the candidates a <c>reload</c> bound to <c>start</c> prints. fzf expands it before there are items, and holds its records back under <c>--sync</c> only.</summary>
    /// <param name="template">The command, its placeholders still in it.</param>
    /// <param name="cancellationToken">Cancels the shell's look-up.</param>
    /// <returns>The candidates; the command starts when they are read.</returns>
    public async ValueTask<IFzfCandidateSource> OpenStartCommandAsync(string template, CancellationToken cancellationToken)
    {
        FzfCommandSource source = await CreateSourceAsync(cancellationToken);
        FzfExpandedCommand command = session.Services.Get<FzfPlaceholderExpander>().ExpandWithoutItems(template, session.Services.Get<IFzfPlaceholderState>());
        source.Start(new FzfSourceCommand(command.Command, commands.ReadEnvironment(), command));
        return CandidatesOf(source);
    }

    /// <summary>Asks for a command to run at the end of the round.</summary>
    /// <param name="request">The command.</param>
    public void Request(FzfReloadRequest request)
    {
        requested?.Command.Dispose();
        requested = request;
        session.Search.AwaitResults();
    }

    /// <summary>Starts the command asked for in the round now ending, unless the round ended the finder.</summary>
    /// <param name="cancellationToken">Cancels the shell's look-up.</param>
    /// <returns>A task that ends when the command is on its way.</returns>
    public async ValueTask StartRequestedAsync(CancellationToken cancellationToken)
    {
        if (requested is null || session.Ending.IsRequested)
        {
            return;
        }

        FzfCommandSource source = await CreateSourceAsync(cancellationToken);
        FzfReloadRequest request = requested;
        requested = null;
        FzfSourceCommand command = new(request.Command.Command, commands.ReadEnvironment(), request.Command);
        if (request.IsSync)
        {
            source.ReloadSync(command);
        }
        else
        {
            source.Reload(command);
        }

        session.Candidates.BeginReload(request.IsSync);
        session.Feed.SwitchTo(CandidatesOf(source));
    }

    /// <summary>Ends the running command, and forgets the one that has not started.</summary>
    /// <returns>A task that ends when no command runs and its temporary files are gone.</returns>
    public async ValueTask StopAsync()
    {
        requested?.Command.Dispose();
        session.Feed.Dispose();
        await running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private async ValueTask<FzfCommandSource> CreateSourceAsync(CancellationToken cancellationToken) => new(
        session.Request.ProcessRunner,
        await commands.ShellAsync(cancellationToken),
        FzfReadSettings.FromOptions(session.Options, session.Request.IsWindows),
        session.Request.TimeProvider);

    private FzfUpdateCandidates CandidatesOf(FzfCommandSource source) =>
        new(source.Updates, stopped => running = RunAfterAsync(running, source, stopped));

    private static async Task RunAfterAsync(Task previous, FzfCommandSource source, CancellationToken stopped)
    {
        await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await source.RunAsync(stopped);
    }
}
