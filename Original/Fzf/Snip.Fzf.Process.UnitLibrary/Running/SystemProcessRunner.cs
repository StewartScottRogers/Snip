using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using System.Runtime.Versioning;
using Snip.SideEffects;
using ChildProcess = System.Diagnostics.Process;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// Runs a child process for real. On Linux and macOS a request that asks for a process group of its own gets one, and cancelling
/// kills that group, as fzf's <c>KillCommand</c> does: also a background process whose shell has exited, and not one that moved to
/// a group of its own (ADR-0302). Every other child is started with <see cref="ChildProcess"/>, and cancelling kills it and the
/// descendants found through their parents, so one whose parent has exited goes on running. That is so for every child on Windows, where
/// fzf sends <c>CTRL_BREAK</c> to the group instead, or kills only the child when that fails.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Starts real child processes, which a unit test cannot; units use ScriptedProcessRunner, and Snip.Fzf.Process.IntegrationTests and the pty differential tests (ADR-0161) run this one.")]
public sealed class SystemProcessRunner : IFzfProcessRunner
{
    private const int WindowsFileNotFound = 2;
    private const int WindowsPathNotFound = 3;

    /// <inheritdoc/>
    public async Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken)
    {
        FzfProcessRequestRules.ThrowIfInvalid(request);
        cancellationToken.ThrowIfCancellationRequested();
        if (SideEffectGate.FindProgramRefusal(string.Join(' ', [request.CommandLine.Program, .. request.CommandLine.Arguments])) is string refusal)
        {
            return FzfProcessResult.NotStarted(refusal);
        }

        (FzfStartedChild? started, string? failure) = Start(request);
        if (started is null)
        {
            return FzfProcessResult.NotStarted(failure!);
        }

        using FzfStartedChild child = started;
        using CancellationTokenRegistration kill = cancellationToken.Register(child.Kill);
        try
        {
            return await CollectAsync(child, request, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested && exception is OperationCanceledException or IOException)
        {
            // The cancelled stream can end this before the registered kill has begun, and disposing the registration would then drop it.
            child.Kill();
            throw new OperationCanceledException(cancellationToken);
        }
    }

    private static (FzfStartedChild? Child, string? Failure) Start(FzfProcessRequest request)
    {
        TerminalStreams terminal = TerminalStreams.Of(request);
        ProcessStartInfo startInfo = StartInfoFor(request);
        if (!OperatingSystem.IsWindows())
        {
            if (FailureOnUnix(startInfo) is string failure)
            {
                return (null, failure);
            }

            terminal.RedirectThroughShell(startInfo);
        }

        try
        {
            return (request.CommandLine.NewProcessGroup && !OperatingSystem.IsWindows() ? StartGroup(startInfo) : StartTree(startInfo, terminal), null);
        }
        catch (Win32Exception exception)
        {
            return (null, FailureOnStart(request.CommandLine.Program, exception));
        }
    }

    [UnsupportedOSPlatform("windows")]
    private static ProcessGroupChild StartGroup(ProcessStartInfo startInfo) =>
        ProcessGroupChild.Start(FzfUnixProgramSearch.PathOf(startInfo.FileName, SearchPathOf(startInfo), Look) ?? startInfo.FileName, startInfo);

    private static ProcessTreeChild StartTree(ProcessStartInfo startInfo, TerminalStreams terminal)
    {
        ChildProcess child = new() { StartInfo = startInfo };
        try
        {
            terminal.Start(child);
            return new ProcessTreeChild(child);
        }
        catch
        {
            child.Dispose();
            throw;
        }
    }

    private static ProcessStartInfo StartInfoFor(FzfProcessRequest request)
    {
        ProcessStartInfo startInfo = new(request.CommandLine.Program)
        {
            UseShellExecute = false,
            RedirectStandardInput = !IsPassedOn(request.StandardInputMode),
            RedirectStandardOutput = !IsPassedOn(request.StandardOutput),
            RedirectStandardError = !IsPassedOn(request.StandardError),
        };
        if (request.CommandLine.RawArguments is not null)
        {
            startInfo.Arguments = request.CommandLine.RawArguments;
        }

        foreach (string argument in request.CommandLine.Arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        foreach (KeyValuePair<string, string> variable in request.Environment)
        {
            startInfo.Environment[variable.Key] = variable.Value;
        }

        return startInfo;
    }

    private static bool IsPassedOn(FzfInputMode mode) => mode is FzfInputMode.Inherit or FzfInputMode.Terminal;

    private static bool IsPassedOn(FzfOutputMode mode) => mode is FzfOutputMode.Inherit or FzfOutputMode.InheritOrTerminal;

    [UnsupportedOSPlatform("windows")]
    private static string? FailureOnUnix(ProcessStartInfo startInfo) =>
        FzfUnixProgramSearch.FailureOf(startInfo.FileName, SearchPathOf(startInfo), Look);

    private static string SearchPathOf(ProcessStartInfo startInfo) => startInfo.Environment.TryGetValue("PATH", out string? path) ? path ?? string.Empty : string.Empty;

    [UnsupportedOSPlatform("windows")]
    private static FzfProgramFile Look(string path)
    {
        if (Directory.Exists(path))
        {
            return FzfProgramFile.Directory;
        }

        const UnixFileMode AnyExecute = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
        return !File.Exists(path) ? FzfProgramFile.Missing
            : (File.GetUnixFileMode(path) & AnyExecute) == 0 ? FzfProgramFile.NotExecutable
            : FzfProgramFile.Executable;
    }

    // Go's words for a program that is not found on Windows (os/exec/lp_windows.go; read, not measured).
    private static string FailureOnStart(string program, Win32Exception exception) =>
        OperatingSystem.IsWindows() && exception.NativeErrorCode is WindowsFileNotFound or WindowsPathNotFound
            ? $"exec: \"{program}\": executable file not found in %PATH%"
            : exception.Message;

    private static async Task<FzfProcessResult> CollectAsync(FzfStartedChild child, FzfProcessRequest request, CancellationToken cancellationToken)
    {
        Task feedInput = FeedInputAsync(child, request, cancellationToken);
        using MemoryStream capturedOutput = new();
        using MemoryStream capturedError = new();
        using OutputSink outputSink = OutputSink.For(request, capturedOutput, cancellationToken);
        Task readOutput = child.StandardOutput is Stream output ? outputSink.CopyFromAsync(output, cancellationToken) : Task.CompletedTask;
        Task readError = request.StandardError switch
        {
            FzfOutputMode.Inherit or FzfOutputMode.InheritOrTerminal => Task.CompletedTask,
            FzfOutputMode.MergeIntoStandardOutput => outputSink.CopyFromAsync(child.StandardError!, cancellationToken),
            FzfOutputMode.Capture => child.StandardError!.CopyToAsync(capturedError, cancellationToken),
            _ => child.StandardError!.CopyToAsync(Stream.Null, cancellationToken),
        };
        await Task.WhenAll(feedInput, readOutput, readError).ConfigureAwait(false);
        outputSink.Complete();
        await outputSink.Reading.ConfigureAwait(false);
        int exitCode = await child.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return new FzfProcessResult(exitCode, capturedOutput.ToArray(), capturedError.ToArray());
    }

    private static async Task FeedInputAsync(FzfStartedChild child, FzfProcessRequest request, CancellationToken cancellationToken)
    {
        if (child.StandardInput is not Stream input)
        {
            return;
        }

        try
        {
            await input.WriteAsync(request.StandardInput, cancellationToken).ConfigureAwait(false);
        }
        catch (IOException)
        {
            // The child exited without reading all its input, as fzf's Go runtime also ignores.
        }
        finally
        {
            input.Close();
        }
    }

    /// <summary>
    /// Where standard output (and standard error merged into it) goes: captured, thrown away, or
    /// written through an in-process pipe that the request's reader reads as the bytes arrive.
    /// </summary>
    private sealed class OutputSink : IDisposable
    {
        private readonly Lock gate = new();
        private readonly Stream target;
        private readonly AnonymousPipeServerStream? pipeWriter;
        private readonly AnonymousPipeClientStream? pipeReader;

        private OutputSink(Stream target, AnonymousPipeServerStream? pipeWriter, AnonymousPipeClientStream? pipeReader, Task reading)
        {
            this.target = target;
            this.pipeWriter = pipeWriter;
            this.pipeReader = pipeReader;
            Reading = reading;
        }

        public Task Reading { get; }

        public static OutputSink For(FzfProcessRequest request, MemoryStream capturedOutput, CancellationToken cancellationToken)
        {
            if (request.StandardOutput == FzfOutputMode.Capture)
            {
                return new OutputSink(capturedOutput, null, null, Task.CompletedTask);
            }

            if (request.StandardOutput != FzfOutputMode.Stream)
            {
                return new OutputSink(Stream.Null, null, null, Task.CompletedTask);
            }

            AnonymousPipeServerStream writer = new(PipeDirection.Out);
            AnonymousPipeClientStream reader = new(PipeDirection.In, writer.ClientSafePipeHandle);
            Task reading = request.StandardOutputReader!(reader, cancellationToken);
            return new OutputSink(writer, writer, reader, reading);
        }

        public async Task CopyFromAsync(Stream source, CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[16 * 1024];
            int count;
            while ((count = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
            {
                lock (gate)
                {
                    target.Write(buffer, 0, count);
                    target.Flush();
                }
            }
        }

        public void Complete() => pipeWriter?.Dispose();

        public void Dispose()
        {
            pipeWriter?.Dispose();
            pipeReader?.Dispose();
        }
    }
}
