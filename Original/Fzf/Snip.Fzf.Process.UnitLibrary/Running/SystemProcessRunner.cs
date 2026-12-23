using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using System.Runtime.Versioning;
using Snip.SideEffects;
using ChildProcess = System.Diagnostics.Process;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// Runs a child process for real with <see cref="ChildProcess"/>. The process group fzf asks for is
/// not created (the BCL cannot set one); cancelling kills the child's whole process tree instead,
/// which ends the same processes fzf's <c>KillCommand</c> ends.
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
        if (SideEffectGate.FindProgramRefusal(string.Join(' ', [request.CommandLine.Program, .. request.CommandLine.Arguments])) is string refusal)
        {
            return FzfProcessResult.NotStarted(refusal);
        }

        TerminalStreams terminal = TerminalStreams.Of(request);
        using ChildProcess child = new() { StartInfo = StartInfoFor(request) };
        if (!OperatingSystem.IsWindows())
        {
            if (FailureOnUnix(child.StartInfo) is string failure)
            {
                return FzfProcessResult.NotStarted(failure);
            }

            terminal.RedirectThroughShell(child.StartInfo);
        }

        try
        {
            terminal.Start(child);
        }
        catch (Win32Exception exception)
        {
            return FzfProcessResult.NotStarted(FailureOnStart(request.CommandLine.Program, exception));
        }

        using CancellationTokenRegistration kill = cancellationToken.Register(() => KillTree(child));
        try
        {
            return await CollectAsync(child, request, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested && exception is OperationCanceledException or IOException)
        {
            throw new OperationCanceledException(cancellationToken);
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

    private static async Task<FzfProcessResult> CollectAsync(ChildProcess child, FzfProcessRequest request, CancellationToken cancellationToken)
    {
        Task feedInput = FeedInputAsync(child, request, cancellationToken);
        using MemoryStream capturedOutput = new();
        using MemoryStream capturedError = new();
        using OutputSink outputSink = OutputSink.For(request, capturedOutput, cancellationToken);
        Task readOutput = IsPassedOn(request.StandardOutput)
            ? Task.CompletedTask
            : outputSink.CopyFromAsync(child.StandardOutput.BaseStream, cancellationToken);
        Task readError = request.StandardError switch
        {
            FzfOutputMode.Inherit or FzfOutputMode.InheritOrTerminal => Task.CompletedTask,
            FzfOutputMode.MergeIntoStandardOutput => outputSink.CopyFromAsync(child.StandardError.BaseStream, cancellationToken),
            FzfOutputMode.Capture => child.StandardError.BaseStream.CopyToAsync(capturedError, cancellationToken),
            _ => child.StandardError.BaseStream.CopyToAsync(Stream.Null, cancellationToken),
        };
        await Task.WhenAll(feedInput, readOutput, readError).ConfigureAwait(false);
        outputSink.Complete();
        await outputSink.Reading.ConfigureAwait(false);
        await child.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return new FzfProcessResult(child.ExitCode, capturedOutput.ToArray(), capturedError.ToArray());
    }

    private static async Task FeedInputAsync(ChildProcess child, FzfProcessRequest request, CancellationToken cancellationToken)
    {
        if (IsPassedOn(request.StandardInputMode))
        {
            return;
        }

        try
        {
            await child.StandardInput.BaseStream.WriteAsync(request.StandardInput, cancellationToken).ConfigureAwait(false);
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

    private static void KillTree(ChildProcess child)
    {
        try
        {
            child.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // It had already exited.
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
