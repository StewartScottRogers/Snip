using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;
using Snip.ProgramStart;
using Snip.SideEffects;
using ChildProcess = System.Diagnostics.Process;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// Runs a child process for real. A request that asks for a process group of its own gets one. On Linux and macOS cancelling
/// kills that group, as fzf's <c>KillCommand</c> does: also a background process whose shell has exited, and not one that moved to
/// a group of its own (ADR-0302). Every child there is started with <c>posix_spawn</c>, and cancelling one without a group kills it and the
/// descendants found through their parents, so one whose parent has exited goes on running. On Windows cancelling does as fzf does: it
/// sends <c>CTRL_BREAK</c> to the child's group, and kills only the child when it has none or that fails (ADR-0514).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Starts real child processes, which a unit test cannot; units use ScriptedProcessRunner, and Snip.Fzf.Process.IntegrationTests and the pty differential tests (ADR-0161) run this one.")]
public sealed class SystemProcessRunner : IFzfProcessRunner
{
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
            cancellationToken.ThrowIfCancellationRequested();
            return FzfProcessResult.NotStarted(failure!);
        }

        return await CollectOrKillAsync(started, request, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Feeds and collects a started child's streams, waits for it to exit and disposes it, or kills it when cancelled.</summary>
    /// <param name="started">The child, which this disposes.</param>
    /// <param name="request">What the child was started for.</param>
    /// <param name="cancellationToken">Kills the child.</param>
    /// <returns>How the child ended.</returns>
    /// <exception cref="OperationCanceledException">The call was cancelled before it had a result to return, also when the child had already ended.</exception>
    internal static async Task<FzfProcessResult> CollectOrKillAsync(FzfStartedChild started, FzfProcessRequest request, CancellationToken cancellationToken)
    {
        using FzfStartedChild child = started;
        using CancellationTokenRegistration kill = cancellationToken.Register(child.Kill);
        try
        {
            FzfProcessResult result = await CollectAsync(child, request, cancellationToken).ConfigureAwait(false);

            // On Windows .NET cancels a waiting read from the thread pool, so the kill can come first: the reads then meet the end of the
            // output, and Process.WaitForExitAsync returns for an exited process whatever its token says.
            cancellationToken.ThrowIfCancellationRequested();
            return result;
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            // The cancelled stream can end this before the registered kill has begun, and disposing the registration would then drop it.
            child.Kill();
            throw new OperationCanceledException(cancellationToken);
        }
    }

    private static (FzfStartedChild? Child, string? Failure) Start(FzfProcessRequest request)
    {
        GoProgramLookup lookup = FzfProgramSearch.Find(request.CommandLine.Program, ProgramFileSystem.OfThisProcess);
        if (lookup.Path is not string path)
        {
            return (null, lookup.Failure);
        }

        // A process group of its own is started and waited for with the C library, which returns where .NET's Process does not.
        bool isWaitedForByProcess = OperatingSystem.IsWindows() || !request.CommandLine.NewProcessGroup;
        if (isWaitedForByProcess && ChildExitSignal.FindWaitRefusal(request.CommandLine.Program) is string refusal)
        {
            return (null, refusal);
        }

        TerminalStreams terminal = TerminalStreams.Of(request);
        ProcessStartInfo startInfo = StartInfoFor(request);
        if (OperatingSystem.IsWindows())
        {
            startInfo.FileName = ProgramStartName.For(request.CommandLine.Program, path, ProgramFileSystem.OfThisProcess);
        }

        try
        {
            return (OperatingSystem.IsWindows() ? StartOnWindows(request, startInfo, terminal) : StartOnUnix(request, path, startInfo, terminal), null);
        }
        catch (Win32Exception exception)
        {
            return (null, FailureOnStart(path, exception));
        }
    }

    // fzf names the program as it was given, and become by the path it found (measured on 0.76.0).
    [UnsupportedOSPlatform("windows")]
    private static FzfStartedChild StartOnUnix(FzfProcessRequest request, string path, ProcessStartInfo startInfo, TerminalStreams terminal)
    {
        SafeFileHandle?[] onTerminal = terminal.Open();
        try
        {
            UnixSpawnRequest spawn = new(
                path,
                [request.ReplacesFinder ? path : request.CommandLine.Program, .. startInfo.ArgumentList],
                [.. startInfo.Environment.Where(variable => variable.Value is not null).Select(variable => $"{variable.Key}={variable.Value}")])
            {
                Streams = onTerminal,
                RedirectsInput = startInfo.RedirectStandardInput,
                RedirectsOutput = startInfo.RedirectStandardOutput,
                RedirectsError = startInfo.RedirectStandardError,
                BlocksNoSignal = true,
            };
            return request.CommandLine.NewProcessGroup
                ? ProcessGroupChild.Start(spawn)
                : new SpawnedTreeChild(SpawnedProgram.Start(new PreparedStart(spawn, null)));
        }
        finally
        {
            Array.ForEach(onTerminal, handle => handle?.Dispose());
        }
    }

    [SupportedOSPlatform("windows")]
    private static ProcessTreeChild StartOnWindows(FzfProcessRequest request, ProcessStartInfo startInfo, TerminalStreams terminal)
    {
        startInfo.CreateNewProcessGroup = request.CommandLine.NewProcessGroup;
        return StartTree(startInfo, terminal, request.CommandLine.NewProcessGroup);
    }

    private static ProcessTreeChild StartTree(ProcessStartInfo startInfo, TerminalStreams terminal, bool leadsOwnGroup)
    {
        ChildProcess child = new() { StartInfo = startInfo };
        try
        {
            terminal.Start(child);
            return new ProcessTreeChild(child, leadsOwnGroup);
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

    // On Windows Go's words, measured with a missing file; .NET's own name the working directory.
    private static string FailureOnStart(string path, Win32Exception exception) =>
        OperatingSystem.IsWindows() ? $"fork/exec {path}: {new Win32Exception(exception.NativeErrorCode).Message}" : exception.Message;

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
        private bool readerHasReturned;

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
            Task reading = ReadThenCloseAsync(request.StandardOutputReader!, reader, cancellationToken);
            return new OutputSink(writer, writer, reader, reading);
        }

        public async Task CopyFromAsync(Stream source, CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[16 * 1024];
            int count;
            while ((count = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
            {
                Write(buffer.AsSpan(0, count));
            }
        }

        public void Complete() => pipeWriter?.Dispose();

        public void Dispose()
        {
            pipeWriter?.Dispose();
            pipeReader?.Dispose();
        }

        // Closing the pipe as soon as nobody reads it keeps a write to it from waiting for ever once it is full.
        private static async Task ReadThenCloseAsync(Func<Stream, CancellationToken, Task> read, AnonymousPipeClientStream reader, CancellationToken cancellationToken)
        {
            try
            {
                await read(reader, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                await reader.DisposeAsync().ConfigureAwait(false);
            }
        }

        private void Write(ReadOnlySpan<byte> bytes)
        {
            lock (gate)
            {
                if (readerHasReturned)
                {
                    return;
                }

                try
                {
                    target.Write(bytes);
                    target.Flush();
                }
                catch (IOException) when (pipeWriter is not null)
                {
                    // The rest is dropped, and the command runs on until it ends or is cancelled.
                    readerHasReturned = true;
                }
            }
        }
    }
}
