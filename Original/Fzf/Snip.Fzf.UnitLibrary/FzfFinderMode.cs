using System.Text;
using Snip.Command.Abstractions;
using Snip.Fzf.Finder.History;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Options;

namespace Snip.Fzf;

/// <summary>
/// fzf's interactive finder, the mode without <c>-f</c>: gives <see cref="FzfFinder"/> the run's terminal, candidates and streams, and
/// reports what stops it from running. <c>--listen</c> is refused, since snip never opens a network port (ADR-0161).
/// </summary>
/// <param name="system">The machine.</param>
internal sealed class FzfFinderMode(FzfFinderSystem system)
{
    /// <summary>The message for <c>--listen</c> and <c>--listen-unsafe</c>, without its line end.</summary>
    internal const string ListenRefusal = "snip fuzzy does not support --listen or --listen-unsafe: snip never opens a network port";

    /// <summary>What fzf 0.76.0 prints off Windows when it has no terminal (measured under <c>setsid</c>), without its line end.</summary>
    internal const string NoTerminalOnUnix = "inappropriate ioctl for device";

    /// <summary>What fzf 0.76.0 prints on Windows when it has no console (measured as a detached process), without its line end.</summary>
    internal const string NoTerminalOnWindows = "The handle is invalid.";

    /// <summary>Runs the finder until something ends it, then prints the selection.</summary>
    /// <param name="options">The parsed options, without <c>-f</c>.</param>
    /// <param name="invocation">The run's streams and cancellation.</param>
    /// <param name="popupScript">The script of the popup this finder runs in (<c>--proxy-script</c>), or <see langword="null"/> outside one.</param>
    /// <returns>fzf's exit code: 0 accepted, 1 nothing matched, 2 an error, 130 aborted, or that of a <c>become</c> command.</returns>
    public async Task<int> RunAsync(FzfOptions options, SnipInvocation invocation, string? popupScript)
    {
        if (AsksToListen(options))
        {
            return Fail(invocation, ListenRefusal);
        }

        // Only a run on this process's own standard input may open a popup: the .NET API and the MCP server give a text.
        if (popupScript is null
            && system.Popup is { } machine
            && machine.InputIsOwn(invocation)
            && FzfPopupPlan.For(options, system.ReadVariable) is { } plan)
        {
            return await new FzfPopupRun(system, machine).RunAsync(plan, invocation).ConfigureAwait(false);
        }

        // The finder measures its signs, rows and borders as --ambidouble says, for this run alone.
        using IDisposable widths = FzfDisplayWidth.CountAmbiguousAsWide(options.Ambidouble, DrawsUnicode(options));
        using MemoryStream output = new();
        using MemoryStream errorOutput = new();
        int exitCode;
        try
        {
            exitCode = await FindAsync(options, invocation, popupScript, output, errorOutput).ConfigureAwait(false);
        }
        catch (Exception failure) when (failure is FzfHistoryException or IOException)
        {
            return Fail(invocation, failure.Message);
        }

        // The finder writes both only once the terminal is restored. The run's own writers take them, as for every other mode.
        invocation.Output.Write(TextOf(output));
        invocation.Output.Flush();
        invocation.Error.Write(TextOf(errorOutput));
        return exitCode;
    }

    private async Task<int> FindAsync(FzfOptions options, SnipInvocation invocation, string? popupScript, Stream output, Stream errorOutput)
    {
        FzfFirstCandidates candidates = new(system, options);
        using FzfOnDemandTerminal terminal = new(
            () => system.OpenTerminal(invocation, options.TtyDefault),
            system.ReadColourDepth(),
            system.IsWindows ? NoTerminalOnWindows : NoTerminalOnUnix);
        FzfFinderRequest request = new(options, terminal, await candidates.OpenAsync(invocation).ConfigureAwait(false), output)
        {
            ErrorOutput = errorOutput,
            TimeProvider = system.Clock,
            ReadEnvironmentVariable = system.ReadVariable,
            IsWindows = system.IsWindows,
            ProcessRunner = popupScript is null
                ? system.ProcessRunner
                : new FzfPopupBecome.Runner(system.ProcessRunner, FzfPopupBecome.FileFor(popupScript)),
        };

        // Whatever ended the finder, its command goes before the run does.
        Task<int> finding = FzfFinder.RunAsync(request, invocation.Cancellation);
        await ((Task)finding).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await candidates.WaitUntilGoneAsync().ConfigureAwait(false);
        return await finding.ConfigureAwait(false);
    }

    private static bool DrawsUnicode(FzfOptions options) =>
        options.InteractiveOrder.LastOrDefault(option => option.Key is "unicode" or "no-unicode").Key != "no-unicode";

    // The last of the options counts, as in fzf.
    private static bool AsksToListen(FzfOptions options) =>
        options.InteractiveOrder.LastOrDefault(option => option.Key is "listen" or "listen-unsafe" or "no-listen").Key is "listen" or "listen-unsafe";

    private static int Fail(SnipInvocation invocation, string message)
    {
        invocation.Error.Write(message + "\n");
        return FzfOptionsParseResult.ErrorExitCode;
    }

    private static string TextOf(MemoryStream written) => Encoding.UTF8.GetString(written.GetBuffer(), 0, (int)written.Length);
}
