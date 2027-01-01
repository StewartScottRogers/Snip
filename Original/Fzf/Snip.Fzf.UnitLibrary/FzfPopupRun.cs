using System.Text;
using Snip.Command.Abstractions;
using Snip.Fzf.Options;
using Snip.Fzf.Process.Running;
using Snip.SideEffects;

namespace Snip.Fzf;

/// <summary>
/// Runs the finder in a tmux or Zellij popup, as fzf 0.76.0's <c>runProxy</c> does (MIT): <c>snip</c> runs itself again inside
/// the popup, streams its standard input there through a named pipe and prints what the finder inside wrote.
/// </summary>
/// <param name="system">The machine.</param>
/// <param name="machine">What the popup uses of it.</param>
internal sealed class FzfPopupRun(FzfFinderSystem system, FzfPopupMachine machine)
{
    private const int FzfAbortedExitCode = 130;

    /// <summary>Opens the popup, waits for the finder in it and prints what it wrote.</summary>
    /// <param name="plan">The popup.</param>
    /// <param name="invocation">The run.</param>
    /// <returns>
    /// The exit code of <c>tmux</c> or <c>zellij</c>, which is the finder's; 0 when that program cannot be started, as fzf 0.76.0
    /// gives (measured); 2 when a popup cannot be prepared or is refused; 128 and the signal's number when a signal ends it.
    /// </returns>
    public async Task<int> RunAsync(FzfPopupPlan plan, SnipInvocation invocation)
    {
        string program = plan.Multiplexer == FzfMultiplexer.Tmux ? "tmux" : "zellij";
        if (SideEffectGate.FindProgramRefusal(program) is { } refusal)
        {
            return Fail(invocation, refusal);
        }

        using CancellationTokenSource ending = CancellationTokenSource.CreateLinkedTokenSource(invocation.Cancellation);
        int signal = 0;
        using IDisposable watch = machine.WatchEndSignals(number =>
        {
            signal = number;
            ending.Cancel();
        });
        try
        {
            using FzfPopupFiles files = FzfPopupFiles.Create(machine.CreatePrivateDirectory());
            return await ShowAsync(plan, invocation, files, ending.Token).ConfigureAwait(false);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return Fail(invocation, failure.Message);
        }
        catch (OperationCanceledException)
        {
            return signal == 0 ? FzfAbortedExitCode : 128 + signal;
        }
    }

    private async Task<int> ShowAsync(
        FzfPopupPlan plan, SnipInvocation invocation, FzfPopupFiles files, CancellationToken cancellationToken)
    {
        // A terminal on standard input stays there: the finder in the popup has its own, and finds its candidates itself.
        string? input = system.InputIsTerminal(invocation) ? null : files.NameOfPipe("input");
        if (input is not null && await MakePipeAsync(input, cancellationToken).ConfigureAwait(false) is { } failure)
        {
            return Fail(invocation, failure);
        }

        List<string> command = [.. machine.OwnCommand, "fuzzy", .. plan.FinderArguments(invocation.Arguments)];
        string text = FzfPopupPlan.Script(machine.ReadEnvironment(), command, input, files.Output);
        await File.WriteAllTextAsync(files.Script, text, cancellationToken).ConfigureAwait(false);
        int exitCode = await OpenWhileFeedingAsync(plan, input, files.Script, cancellationToken).ConfigureAwait(false);
        return await FinishAsync(exitCode, invocation, files, cancellationToken).ConfigureAwait(false);
    }

    private async Task<string?> MakePipeAsync(string path, CancellationToken cancellationToken)
    {
        FzfProcessResult pipe = await RunAsync("mkfifo", ["-m", "600", path], FzfInputMode.None, cancellationToken).ConfigureAwait(false);
        return pipe switch
        {
            { StartFailure: { } failure } => failure,
            { ExitCode: 0 } => null,
            _ => Encoding.UTF8.GetString(pipe.StandardError.Span).TrimEnd('\n'),
        };
    }

    private async Task<int> FinishAsync(int exitCode, SnipInvocation invocation, FzfPopupFiles files, CancellationToken cancellationToken)
    {
        byte[] written = await File.ReadAllBytesAsync(files.Output, cancellationToken).ConfigureAwait(false);
        invocation.Output.Write(Encoding.UTF8.GetString(written));
        invocation.Output.Flush();
        if (exitCode != FzfPopupBecome.ExitCode)
        {
            return exitCode;
        }

        byte[] handedBack = await File.ReadAllBytesAsync(files.Become, cancellationToken).ConfigureAwait(false);
        return await BecomeAsync(handedBack, invocation, files, cancellationToken).ConfigureAwait(false);
    }

    // The candidates go to the pipe while the popup is up: cat takes this process's own standard input, and is stopped with it.
    private async Task<int> OpenWhileFeedingAsync(FzfPopupPlan plan, string? input, string script, CancellationToken cancellationToken)
    {
        using CancellationTokenSource feeding = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task feeder = FeedAsync(input, feeding.Token);

        // However the popup ended, the feeder is stopped before the run goes on.
        Task<int> popup = OpenAsync(plan, script, cancellationToken);
        await ((Task)popup).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await feeding.CancelAsync().ConfigureAwait(false);
        await feeder.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return await popup.ConfigureAwait(false);
    }

    private Task FeedAsync(string? input, CancellationToken cancellationToken) => input is null
        ? Task.CompletedTask
        : RunAsync("sh", ["-c", "exec cat > \"$1\"", "sh", input], FzfInputMode.Inherit, cancellationToken);

    private async Task<int> OpenAsync(FzfPopupPlan plan, string script, CancellationToken cancellationToken)
    {
        (string program, IReadOnlyList<string> arguments) = plan.Command(machine.WorkingDirectory, script);
        FzfProcessRequest request = new(new FzfCommandLine(program, arguments, null, false))
        {
            StandardOutput = FzfOutputMode.Discard,
            StandardError = FzfOutputMode.Inherit,
        };
        FzfProcessResult popup = await system.ProcessRunner.RunAsync(request, cancellationToken).ConfigureAwait(false);
        return popup.StartFailure is null ? popup.ExitCode : 0;
    }

    private async Task<int> BecomeAsync(byte[] handedBack, SnipInvocation invocation, FzfPopupFiles files, CancellationToken cancellationToken)
    {
        if (FzfPopupBecome.Read(handedBack) is not { } request)
        {
            return Fail(invocation, "invalid become command");
        }

        // The command may run for as long as the user likes: nothing of the popup is kept until it ends.
        files.Dispose();
        FzfProcessResult result = await system.ProcessRunner.RunAsync(request, cancellationToken).ConfigureAwait(false);
        if (result.StartFailure is null)
        {
            return result.ExitCode;
        }

        invocation.Error.Write($"fzf (become): {result.StartFailure}\n");
        return 127;
    }

    private Task<FzfProcessResult> RunAsync(string program, string[] arguments, FzfInputMode input, CancellationToken cancellationToken) =>
        system.ProcessRunner.RunAsync(
            new FzfProcessRequest(FzfCommandLine.Of(program, arguments)) { StandardInputMode = input, StandardOutput = FzfOutputMode.Discard },
            cancellationToken);

    private static int Fail(SnipInvocation invocation, string message)
    {
        invocation.Error.Write(message + "\n");
        return FzfOptionsParseResult.ErrorExitCode;
    }
}
