using System.Diagnostics.CodeAnalysis;
using Snip.Command.Abstractions;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Walker;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Source.Reading;
using Snip.Fzf.Source.Walking;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform;
using Snip.UserSettings;

namespace Snip.Fzf;

/// <summary>What <c>snip fuzzy</c> uses of the machine, each through a seam tests replace.</summary>
/// <param name="OpenTerminal">Opens the terminal of a run, in raw mode; it is given <c>--tty-default</c>'s device.</param>
/// <param name="ReadColourDepth">Finds how many colours the terminal shows, without opening it.</param>
/// <param name="InputIsTerminal">Whether a run's standard input is a terminal.</param>
/// <param name="ReadVariable">Reads an environment variable, null when it is not set.</param>
/// <param name="IsWindows">Whether Windows' rules and messages apply.</param>
/// <param name="ProcessRunner">Runs the commands of the finder and of <c>-f</c>.</param>
/// <param name="Clock">Times everything the finder does.</param>
/// <param name="ReadWalkerSystem">Gives the disk the directory walker lists.</param>
internal sealed record FzfFinderSystem(
    Func<SnipInvocation, string, FzfTerminalOpening> OpenTerminal,
    Func<TerminalColourDepth> ReadColourDepth,
    Func<SnipInvocation, bool> InputIsTerminal,
    Func<string, string?> ReadVariable,
    bool IsWindows,
    IFzfProcessRunner ProcessRunner,
    TimeProvider Clock,
    Func<FzfWalkerSystem> ReadWalkerSystem)
{
    /// <summary>Gets what a tmux or Zellij popup uses of the machine, or <see langword="null"/> where none can open.</summary>
    public FzfPopupMachine? Popup { get; init; }

    /// <summary>
    /// Tells whether nothing is piped to a run, so that the candidates come from somewhere else than its standard input: that is
    /// a terminal, or a host's caller gave none (ADR-0584).
    /// </summary>
    /// <param name="invocation">The run.</param>
    /// <returns>Whether standard input is to be left unread.</returns>
    public bool NothingIsPiped(SnipInvocation invocation) => invocation.Input is NoStandardInputReader || InputIsTerminal(invocation);

    /// <summary>The real machine this process runs on.</summary>
    /// <returns>The system.</returns>
    [ExcludeFromCodeCoverage(Justification = "Only names the real terminal, console, disk and processes; FzfFinderModeTests replace each.")]
    public static FzfFinderSystem ForThisMachine() => new(
        (invocation, ttyDevice) => FzfTerminalInput.IsOfThisProcess(invocation.Input, Console.In)
            ? FzfTerminalFactory.Open(ttyDevice)
            : new FzfTerminalUnavailable("The run was given a text as its standard input, not this process's own."),
        FzfTerminalFactory.ColourDepth,
        FzfTerminalInput.IsTerminal,
        UserSettingsGate.ReadVariable,
        OperatingSystem.IsWindows(),
        new SystemProcessRunner(),
        TimeProvider.System,
        () => FzfWalkerSystem.ForThisProcess(Environment.GetEnvironmentVariable))
    {
        // Windows has no named pipes a shell can open (ADR-0538).
        Popup = OperatingSystem.IsWindows() ? null : FzfPopupMachine.ForThisMachine(),
    };

    /// <summary>Creates the walker that lists the candidates when neither standard input nor a command gives them.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The walker, not yet started.</returns>
    public FzfWalkerSource CreateWalker(FzfOptions options) =>
        new(FzfWalkerSettings.From(options), FzfReadSettings.FromOptions(options, IsWindows), ReadWalkerSystem(), Clock);

    /// <summary>Chooses the shell that runs the commands giving candidates, by <c>--with-shell</c> and <c>SHELL</c>.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="cancellationToken">Cancels <c>cygpath</c>, which turns an MSYS shell path into a Windows one.</param>
    /// <returns>The shell.</returns>
    public Task<FzfShell> ChooseShellAsync(FzfOptions options, CancellationToken cancellationToken) =>
        FzfShell.Choose(
            IsWindows ? FzfPlatform.Windows : FzfPlatform.Unix,
            ReadVariable("SHELL"),
            options.InteractiveSettings.GetValueOrDefault("with-shell") ?? string.Empty)
            .WithWindowsProgramPathAsync(ProcessRunner, cancellationToken);
}
