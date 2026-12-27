using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Miller;

/// <summary>
/// A Windows job object that holds a started program and every program started under it. A walk of the process tree does not find a
/// program whose parent has gone, and MSYS2's <c>sh</c> starts each program through a process that goes (ADR-0513). Closing the job stops
/// nothing: a command that ends by itself leaves running what it leaves running without a job.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Holds a real child process, on Windows only; Snip.Conformance.Miller.IntegrationTests run it.")]
internal sealed class WindowsProcessJob : IDisposable
{
    private readonly SafeFileHandle job;

    private WindowsProcessJob(SafeFileHandle job) => this.job = job;

    /// <summary>Makes a job and puts a program in it. What the program starts from then on is in the job too.</summary>
    /// <param name="process">The program's handle.</param>
    /// <returns>The job, or <see langword="null"/> when the system gives none or the program has ended.</returns>
    public static WindowsProcessJob? Holding(nint process)
    {
        SafeFileHandle job = CreateJobObject(0, null);
        if (!job.IsInvalid && AssignProcessToJobObject(job, process))
        {
            return new WindowsProcessJob(job);
        }

        job.Dispose();
        return null;
    }

    /// <summary>Stops every program that is in the job.</summary>
    public void Terminate() => _ = TerminateJobObject(this.job, 1);

    /// <inheritdoc/>
    public void Dispose() => this.job.Dispose();

    [DllImport("kernel32.dll", EntryPoint = "CreateJobObjectW", CharSet = CharSet.Unicode)]
    private static extern SafeFileHandle CreateJobObject(nint security, string? name);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AssignProcessToJobObject(SafeFileHandle job, nint process);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TerminateJobObject(SafeFileHandle job, int exitCode);
}
