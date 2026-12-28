using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Snip.SideEffects;

namespace Snip.ProgramStart;

/// <summary>A program that runs, and this process's ends of its pipes.</summary>
/// <param name="Running">The program.</param>
/// <param name="Input">Writes to its standard input; <see langword="null"/> when that is not a pipe.</param>
/// <param name="Output">Reads its standard output; <see langword="null"/> when that is not a pipe.</param>
/// <param name="Error">Reads its standard error; <see langword="null"/> when that is not a pipe.</param>
[ExcludeFromCodeCoverage(Justification = "Holds a real child process; Integration tests of this library and of the ports that start programs run it.")]
public sealed record SpawnedProgram(RunningProgram Running, Stream? Input, Stream? Output, Stream? Error) : IDisposable
{
    /// <summary>Starts a program.</summary>
    /// <param name="start">The program and what it gets.</param>
    /// <returns>The running program.</returns>
    /// <exception cref="SideEffectRefusedException">Programs are refused here; nothing was started.</exception>
    /// <exception cref="Win32Exception">The system did not start it.</exception>
    public static SpawnedProgram Start(PreparedStart start)
    {
        ArgumentNullException.ThrowIfNull(start);
        return start.WithUnixSpawn is UnixSpawnRequest request ? Start(request) : WindowsSpawn.Start(start.WithWindowsSpawn!);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Input?.Dispose();
        Output?.Dispose();
        Error?.Dispose();
        Running.Dispose();
    }

    private static SpawnedProgram Start(UnixSpawnRequest request)
    {
        SideEffectGate.ThrowIfProgramRefused(request.Path);
        AnonymousPipeServerStream?[] pipes = new AnonymousPipeServerStream?[3];
        try
        {
            // Neither end is inheritable, so no other child can hold a pipe open; the spawn makes the child's own copies.
            pipes[0] = request.RedirectsInput ? new AnonymousPipeServerStream(PipeDirection.Out, HandleInheritability.None) : null;
            pipes[1] = request.RedirectsOutput ? new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.None) : null;
            pipes[2] = request.RedirectsError ? new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.None) : null;
            SafeHandle?[] streams = [.. pipes.Select((pipe, index) => pipe?.ClientSafePipeHandle ?? request.Streams.ElementAtOrDefault(index))];
            int error = Spawn(request with { Streams = streams }, out int processId);
            if (error != 0)
            {
                throw new Win32Exception(error);
            }

            // The program has its own copies now; ours would keep each pipe from ever ending.
            Array.ForEach(pipes, pipe => pipe?.DisposeLocalCopyOfClientHandle());
            return new SpawnedProgram(new UnixRunningProgram(processId), pipes[0], pipes[1], pipes[2]);
        }
        catch
        {
            Array.ForEach(pipes, pipe => pipe?.Dispose());
            throw;
        }
    }

    private static int Spawn(UnixSpawnRequest request, out int processId)
    {
        try
        {
            return UnixSpawn.Start(request, out processId);
        }
        catch (EntryPointNotFoundException) when (request.WorkingDirectory is not null)
        {
            return UnixSpawn.Start(request.ThroughShellInItsDirectory(), out processId);
        }
    }
}
