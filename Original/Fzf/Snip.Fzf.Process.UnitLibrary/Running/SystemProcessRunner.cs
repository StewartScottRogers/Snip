using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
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
    /// <inheritdoc/>
    public async Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken)
    {
        FzfProcessRequestRules.ThrowIfInvalid(request);
        cancellationToken.ThrowIfCancellationRequested();
        using ChildProcess child = new() { StartInfo = StartInfoFor(request) };
        try
        {
            child.Start();
        }
        catch (Win32Exception exception)
        {
            return FzfProcessResult.NotStarted(exception.Message);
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
            RedirectStandardInput = request.StandardInputMode != FzfInputMode.Inherit,
            RedirectStandardOutput = request.StandardOutput != FzfOutputMode.Inherit,
            RedirectStandardError = request.StandardError != FzfOutputMode.Inherit,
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

    private static async Task<FzfProcessResult> CollectAsync(ChildProcess child, FzfProcessRequest request, CancellationToken cancellationToken)
    {
        Task feedInput = FeedInputAsync(child, request, cancellationToken);
        using MemoryStream capturedOutput = new();
        using MemoryStream capturedError = new();
        using OutputSink outputSink = OutputSink.For(request, capturedOutput, cancellationToken);
        Task readOutput = request.StandardOutput == FzfOutputMode.Inherit
            ? Task.CompletedTask
            : outputSink.CopyFromAsync(child.StandardOutput.BaseStream, cancellationToken);
        Task readError = request.StandardError switch
        {
            FzfOutputMode.Inherit => Task.CompletedTask,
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
        if (request.StandardInputMode == FzfInputMode.Inherit)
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
