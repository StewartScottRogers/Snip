using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Snip.SideEffects;

namespace Snip.ProgramStart;

/// <summary>A program that runs, and this process's ends of its pipes.</summary>
/// <param name="Process">The process.</param>
/// <param name="Input">Writes to its standard input; <see langword="null"/> when that is not a pipe.</param>
/// <param name="Output">Reads its standard output; <see langword="null"/> when that is not a pipe.</param>
/// <param name="Error">Reads its standard error; <see langword="null"/> when that is not a pipe.</param>
[ExcludeFromCodeCoverage(Justification = "Holds a real child process; Integration tests of this library and of the ports that start programs run it.")]
public sealed record SpawnedProgram(Process Process, Stream? Input, Stream? Output, Stream? Error) : IDisposable
{
    /// <summary>Starts a program.</summary>
    /// <param name="start">The program and what it gets.</param>
    /// <returns>The running program.</returns>
    /// <exception cref="SideEffectRefusedException">Programs are refused here; nothing was started.</exception>
    /// <exception cref="System.ComponentModel.Win32Exception">The system did not start it.</exception>
    public static SpawnedProgram Start(PreparedStart start)
    {
        ArgumentNullException.ThrowIfNull(start);
        if (start.WithProcess is not ProcessStartInfo info)
        {
            return WindowsSpawn.Start(start.WithWindowsSpawn!);
        }

        SideEffectGate.ThrowIfProgramRefused(info.FileName);
        Process process = System.Diagnostics.Process.Start(info)!;
        return new SpawnedProgram(
            process,
            info.RedirectStandardInput ? process.StandardInput.BaseStream : null,
            info.RedirectStandardOutput ? process.StandardOutput.BaseStream : null,
            info.RedirectStandardError ? process.StandardError.BaseStream : null);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Input?.Dispose();
        Output?.Dispose();
        Error?.Dispose();
        Process.Dispose();
    }
}
