using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using System.Runtime.Versioning;
using ChildProcess = System.Diagnostics.Process;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// Runs a child process for real. Off Windows a request with <see cref="FzfCommandLine.NewProcessGroup"/> gets a process group of its
/// own, and cancelling kills the group as fzf's <c>KillCommand</c> does, also a process whose shell has exited
/// (<see cref="UnixProcessGroupChild"/>). Any other child is killed with the descendants that can be found through their parents;
/// one whose parent has exited keeps running (<see cref="ProcessTreeChild"/>).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Starts real child processes, which a unit test cannot; units use ScriptedProcessRunner and the pty differential tests (ADR-0161) run this one.")]
public sealed class SystemProcessRunner : IFzfProcessRunner
{
    private const int WindowsFileNotFound = 2;
    private const int WindowsPathNotFound = 3;

    /// <inheritdoc/>
    public async Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken)
    {
        FzfProcessRequestRules.ThrowIfInvalid(request);
        cancellationToken.ThrowIfCancellationRequested();
        TerminalStreams terminal = TerminalStreams.Of(request);
        ProcessStartInfo startInfo = StartInfoFor(request);
        if (!OperatingSystem.IsWindows())
        {
            if (FailureOnUnix(startInfo) is string failure)
            {
                return FzfProcessResult.NotStarted(failure);
            }

            terminal.RedirectThroughShell(startInfo);
        }

        IStartedChild started;
        try
        {
            started = Start(startInfo, terminal, request.CommandLine.NewProcessGroup);
        }
        catch (Win32Exception exception)
        {
            return FzfProcessResult.NotStarted(FailureOnStart(request.CommandLine.Program, exception));
        }

        using IStartedChild child = started;
        using CancellationTokenRegistration kill = cancellationToken.Register(child.Kill);
        try
        {
            return await CollectAsync(child, request, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested && exception is OperationCanceledException or IOException)
        {
            throw new OperationCanceledException(cancellationToken);
        }
    }

    private static IStartedChild Start(ProcessStartInfo startInfo, TerminalStreams terminal, bool hasOwnProcessGroup)
    {
        if (hasOwnProcessGroup && !OperatingSystem.IsWindows())
        {
            return UnixProcessGroupChild.Start(startInfo);
        }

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
        FzfUnixProgramSearch.FailureOf(startInfo.FileName, startInfo.Environment["PATH"] ?? string.Empty, Look);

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

    private static async Task<FzfProcessResult> CollectAsync(IStartedChild child, FzfProcessRequest request, CancellationToken cancellationToken)
    {
        Task feedInput = FeedInputAsync(child, request, cancellationToken);
        using MemoryStream capturedOutput = new();
        using MemoryStream capturedError = new();
        using OutputSink outputSink = OutputSink.For(request, capturedOutput, cancellationToken);
        Task readOutput = IsPassedOn(request.StandardOutput)
            ? Task.CompletedTask
            : outputSink.CopyFromAsync(child.StandardOutput, cancellationToken);
        Task readError = request.StandardError switch
        {
            FzfOutputMode.Inherit or FzfOutputMode.InheritOrTerminal => Task.CompletedTask,
            FzfOutputMode.MergeIntoStandardOutput => outputSink.CopyFromAsync(child.StandardError, cancellationToken),
            FzfOutputMode.Capture => child.StandardError.CopyToAsync(capturedError, cancellationToken),
            _ => child.StandardError.CopyToAsync(Stream.Null, cancellationToken),
        };
        await Task.WhenAll(feedInput, readOutput, readError).ConfigureAwait(false);
        outputSink.Complete();
        await outputSink.Reading.ConfigureAwait(false);
        await child.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return new FzfProcessResult(child.ReadExitCode(), capturedOutput.ToArray(), capturedError.ToArray());
    }

    private static async Task FeedInputAsync(IStartedChild child, FzfProcessRequest request, CancellationToken cancellationToken)
    {
        if (IsPassedOn(request.StandardInputMode))
        {
            return;
        }

        try
        {
            await child.StandardInput.WriteAsync(request.StandardInput, cancellationToken).ConfigureAwait(false);
        }
        catch (IOException)
        {
            // The child exited without reading all its input, as fzf's Go runtime also ignores.
        }
        finally
        {
            child.StandardInput.Close();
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
