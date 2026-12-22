using System.Diagnostics.CodeAnalysis;
using Snip.Command.Abstractions;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Source.Walking;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform;

namespace Snip.Fzf;

/// <summary>What the interactive finder uses of the machine, each through a seam tests replace.</summary>
/// <param name="OpenTerminal">Opens the terminal of a run, in raw mode.</param>
/// <param name="ReadColourDepth">Finds how many colours the terminal shows, without opening it.</param>
/// <param name="InputIsTerminal">Whether a run's standard input is a terminal.</param>
/// <param name="ReadVariable">Reads an environment variable, null when it is not set.</param>
/// <param name="IsWindows">Whether Windows' rules and messages apply.</param>
/// <param name="ProcessRunner">Runs the finder's commands.</param>
/// <param name="Clock">Times everything the finder does.</param>
/// <param name="ReadWalkerSystem">Gives the disk the directory walker lists.</param>
internal sealed record FzfFinderSystem(
    Func<SnipInvocation, FzfTerminalOpening> OpenTerminal,
    Func<TerminalColourDepth> ReadColourDepth,
    Func<SnipInvocation, bool> InputIsTerminal,
    Func<string, string?> ReadVariable,
    bool IsWindows,
    IFzfProcessRunner ProcessRunner,
    TimeProvider Clock,
    Func<FzfWalkerSystem> ReadWalkerSystem)
{
    /// <summary>The real machine this process runs on.</summary>
    /// <returns>The system.</returns>
    [ExcludeFromCodeCoverage(Justification = "Only names the real terminal, console, disk and processes; FzfFinderModeTests replace each.")]
    public static FzfFinderSystem ForThisMachine() => new(
        invocation => FzfTerminalInput.IsOfThisProcess(invocation.Input, Console.In)
            ? FzfTerminalFactory.Open()
            : new FzfTerminalUnavailable("The run was given a text as its standard input, not this process's own."),
        FzfTerminalFactory.ColourDepth,
        FzfTerminalInput.IsTerminal,
        Environment.GetEnvironmentVariable,
        OperatingSystem.IsWindows(),
        new SystemProcessRunner(),
        TimeProvider.System,
        () => FzfWalkerSystem.ForThisProcess(Environment.GetEnvironmentVariable));
}
