using Snip.Command.Abstractions;
using Snip.Fzf.Finder.Execution;
using Snip.Fzf.Finder.History;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Walker;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Source.Commands;
using Snip.Fzf.Source.Reading;
using Snip.Fzf.Source.Walking;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform;

namespace Snip.Fzf;

/// <summary>
/// fzf's interactive finder, for a run without <c>--filter</c>: chooses where the candidates come from, opens the terminal and
/// turns failures into fzf's message and exit code. Only a host that lends its terminal gets it (ADR-0185).
/// </summary>
/// <param name="host">The process it runs in.</param>
internal sealed class FzfFinderMode(FzfFinderHost host)
{
    /// <summary>What <c>--listen</c> and <c>--listen-unsafe</c> are answered with (ADR-0161).</summary>
    internal const string ListenRefusal = "--listen is not supported: snip never opens a network port";

    /// <summary>Runs the finder until something ends it.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="invocation">Says whether there is a terminal to take, and gets the error messages.</param>
    /// <returns>fzf's exit code: 0 accepted, 1 nothing matched, 2 an error, 130 aborted, or that of a <c>become</c> command.</returns>
    public async Task<int> RunAsync(FzfOptions options, SnipInvocation invocation)
    {
        if (Listens(options))
        {
            return Fail(invocation, ListenRefusal);
        }

        if (!invocation.MayUseTerminal)
        {
            return Fail(invocation, NoTerminalMessage());
        }

        FzfTerminalOpening opening = host.OpenTerminal();
        using IDisposable? opened = opening as IDisposable;
        IFzfTerminal terminal = opening is FzfTerminalOpened { Terminal: IFzfTerminal real } ? real : new FzfMissingTerminal(NoTerminalMessage());
        try
        {
            FzfFinderRequest request = await RequestAsync(options, terminal, invocation.Cancellation).ConfigureAwait(false);
            return await FzfFinder.RunAsync(request, invocation.Cancellation).ConfigureAwait(false);
        }
        catch (Exception failure) when (failure is IOException or FzfHistoryException)
        {
            return Fail(invocation, failure.Message);
        }
    }

    private static bool Listens(FzfOptions options) =>
        options.InteractiveOrder.LastOrDefault(option => option.Key is "listen" or "listen-unsafe" or "no-listen").Key is "listen" or "listen-unsafe";

    private static int Fail(SnipInvocation invocation, string message)
    {
        invocation.Error.Write(message + "\n");
        return FzfOptionsParseResult.ErrorExitCode;
    }

    // Measured with fzf 0.76.0 started without a controlling terminal (setsid) and without a console (DETACHED_PROCESS).
    private string NoTerminalMessage() => host.IsWindows ? "The handle is invalid." : "inappropriate ioctl for device";

    private async ValueTask<FzfFinderRequest> RequestAsync(FzfOptions options, IFzfTerminal terminal, CancellationToken cancellationToken)
    {
        bool isInputTerminal = host.IsInputTerminal();
        FzfOptions ranked = isInputTerminal && !options.ChoosesRanking && !FzfStartReload.DecidesCandidates(options)
            ? options.WithScheme(FzfScheme.Path)
            : options;
        IFzfCandidateSource candidates = await CandidatesAsync(ranked, isInputTerminal, cancellationToken).ConfigureAwait(false);
        return new FzfFinderRequest(ranked, terminal, candidates, host.OpenOutput())
        {
            ErrorOutput = host.OpenError(),
            ReadEnvironmentVariable = host.ReadEnvironmentVariable,
            IsWindows = host.IsWindows,
            ProcessRunner = host.ProcessRunner,
            TimeProvider = host.TimeProvider,
        };
    }

    /// <summary>Standard input unless it is the terminal; then what <c>FZF_DEFAULT_COMMAND</c> prints, or without one the files below the walker's roots.</summary>
    private async ValueTask<IFzfCandidateSource> CandidatesAsync(FzfOptions options, bool isInputTerminal, CancellationToken cancellationToken)
    {
        FzfReadSettings reading = FzfReadSettings.FromOptions(options, host.IsWindows);
        if (!isInputTerminal)
        {
            return new FzfStreamCandidates(new FzfStreamSource(host.OpenInput(), reading, host.TimeProvider));
        }

        if (host.ReadEnvironmentVariable("FZF_DEFAULT_COMMAND") is { Length: > 0 } defaultCommand)
        {
            FzfShell shell = await FzfFinderShell.Choose(options, host.IsWindows, host.ReadEnvironmentVariable)
                .WithWindowsProgramPathAsync(host.ProcessRunner, cancellationToken).ConfigureAwait(false);
            FzfCommandSource command = new(host.ProcessRunner, shell, reading, host.TimeProvider);
            command.Start(new FzfSourceCommand(defaultCommand, []));
            return new FzfUpdateCandidates(command.Updates, command.RunAsync);
        }

        FzfWalkerSource files = new(FzfWalkerSettings.From(options), reading, host.OpenWalkerSystem(), host.TimeProvider);
        return new FzfUpdateCandidates(files.Updates, files.RunAsync);
    }
}
