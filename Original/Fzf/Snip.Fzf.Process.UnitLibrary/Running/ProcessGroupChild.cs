using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using Snip.ProgramStart;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// A child on Linux or macOS that leads a process group of its own, as fzf's <c>Setpgid</c> gives it (ADR-0302). Killing it kills
/// the group: also a background process whose shell has exited, and not one that moved to a group of its own.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Starts a real child process; Snip.Fzf.Process.IntegrationTests run it.")]
internal sealed class ProcessGroupChild : FzfStartedChild
{
    private readonly AnonymousPipeServerStream?[] streams;
    private readonly UnixProcessGroup group;
    private readonly Task exited;

    private ProcessGroupChild(AnonymousPipeServerStream?[] streams, int processId)
    {
        LibcProcessCalls calls = new();
        this.streams = streams;
        group = new UnixProcessGroup(processId, calls);
        exited = Task.Factory.StartNew(() => calls.WaitForExit(processId), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    /// <inheritdoc/>
    public override Stream? StandardInput => streams[0];

    /// <inheritdoc/>
    public override Stream? StandardOutput => streams[1];

    /// <inheritdoc/>
    public override Stream? StandardError => streams[2];

    /// <summary>Starts a program in a new process group.</summary>
    /// <param name="path">The program's path; <c>PATH</c> is not searched.</param>
    /// <param name="startInfo">Its name, arguments and variables, and which streams are redirected.</param>
    /// <returns>The child.</returns>
    /// <exception cref="Win32Exception">The program did not start.</exception>
    public static ProcessGroupChild Start(string path, ProcessStartInfo startInfo)
    {
        AnonymousPipeServerStream?[] streams = new AnonymousPipeServerStream?[3];
        try
        {
            // Neither end is inheritable, so no other child can hold a pipe open; the spawn makes the child's own copies.
            streams[0] = startInfo.RedirectStandardInput ? new AnonymousPipeServerStream(PipeDirection.Out, HandleInheritability.None) : null;
            streams[1] = startInfo.RedirectStandardOutput ? new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.None) : null;
            streams[2] = startInfo.RedirectStandardError ? new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.None) : null;
            UnixSpawnRequest request = new(
                path,
                [startInfo.FileName, .. startInfo.ArgumentList],
                [.. startInfo.Environment.Where(variable => variable.Value is not null).Select(variable => $"{variable.Key}={variable.Value}")])
            {
                Streams = [.. streams.Select(stream => stream?.ClientSafePipeHandle)],
                LeadsNewProcessGroup = true,
                BlocksNoSignal = true,
            };
            int error = UnixSpawn.Start(request, out int processId);
            if (error != 0)
            {
                throw new Win32Exception(error);
            }

            Array.ForEach(streams, stream => stream?.DisposeLocalCopyOfClientHandle());
            return new ProcessGroupChild(streams, processId);
        }
        catch
        {
            Array.ForEach(streams, stream => stream?.Dispose());
            throw;
        }
    }

    /// <inheritdoc/>
    public override void Kill() => group.Kill();

    /// <inheritdoc/>
    public override async Task<int> WaitForExitAsync(CancellationToken cancellationToken)
    {
        await exited.WaitAsync(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return group.Reap() ?? 0;
    }

    /// <inheritdoc/>
    public override void Dispose()
    {
        Array.ForEach(streams, stream => stream?.Dispose());
        _ = exited.ContinueWith(_ => group.Reap(), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
    }
}
