using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Snip.ProgramStart;

/// <summary>A started program: waits for it, gives how it ended and kills it. Disposing lets go of it, and it goes on if it still runs.</summary>
[ExcludeFromCodeCoverage(Justification = "Only a real child process has one; Integration tests of this library and of the ports that start programs run it.")]
public abstract class RunningProgram : IDisposable
{
    /// <summary>Gets the exit code of a program that has ended: on Linux and macOS 128 and the signal's number when a signal ended it.</summary>
    public abstract int ExitCode { get; }

    /// <summary>Gets the program's ID, which belongs to no other process while the program is held and has not ended.</summary>
    public abstract int ProcessId { get; }

    /// <summary>Gives a process that .NET holds as a running program.</summary>
    /// <param name="process">The process, which the program disposes.</param>
    /// <returns>The program.</returns>
    public static RunningProgram Of(Process process) => new ProcessRunningProgram(process);

    /// <summary>Waits for the program to end.</summary>
    public abstract void WaitForExit();

    /// <summary>Waits for the program to end.</summary>
    /// <param name="cancellationToken">Stops the wait, and not the program.</param>
    /// <returns>A task that ends with the program.</returns>
    public abstract Task WaitForExitAsync(CancellationToken cancellationToken);

    /// <summary>Kills the program alone, so that what it started goes on. Does nothing once it is gone.</summary>
    public abstract void Kill();

    /// <summary>Kills the program and the descendants found through their parents. Does nothing once it is gone.</summary>
    public abstract void KillTree();

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Lets go of what is held.</summary>
    /// <param name="disposing">Whether <see cref="Dispose()"/> was called.</param>
    protected virtual void Dispose(bool disposing)
    {
    }

    private sealed class ProcessRunningProgram(Process process) : RunningProgram
    {
        public override int ExitCode => process.ExitCode;

        public override int ProcessId => process.Id;

        public override void Kill() => process.Kill();

        public override void WaitForExit() => process.WaitForExit();

        public override Task WaitForExitAsync(CancellationToken cancellationToken) => process.WaitForExitAsync(cancellationToken);

        public override void KillTree() => process.Kill(entireProcessTree: true);

        protected override void Dispose(bool disposing) => process.Dispose();
    }
}
