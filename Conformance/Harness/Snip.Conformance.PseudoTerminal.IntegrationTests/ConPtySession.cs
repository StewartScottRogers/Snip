using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.PseudoTerminal;

/// <summary>
/// One program running in a Windows pseudo-console (ConPTY), its three standard streams all the terminal. The program
/// and all it starts are in a job that ends with the session, or with this process, so a failed test leaves none
/// running and nothing else is ever killed.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class ConPtySession : PtySession
{
    private const int KilledExitCode = 137;
    private const int ExtendedLimitInformation = 9;
    private const uint KillOnJobClose = 0x2000;
    private const uint StartWithStandardHandles = 0x100;
    private const uint ExtendedStartupInformation = 0x80000;
    private const uint UnicodeEnvironment = 0x400;
    private const nint PseudoConsoleAttribute = 0x20016;
    private const nint JobListAttribute = 0x2000D;

    private readonly AnonymousPipeServerStream keyboard = new(PipeDirection.Out, HandleInheritability.None);
    private readonly AnonymousPipeServerStream output = new(PipeDirection.In, HandleInheritability.None);
    private readonly SafeFileHandle job;
    private readonly nint pseudoConsole;
    private readonly SafeWaitHandle program;
    private readonly TaskCompletionSource exited = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ManualResetEvent programEnd = new(initialState: false);
    private readonly RegisteredWaitHandle exitWatch;
    private readonly Task reading;
    private bool isClosed;

    private ConPtySession(ProcessCommand command, TerminalSize size)
        : base(size)
    {
        job = CreateKillingJob();
        Marshal.ThrowExceptionForHR(CreatePseudoConsole(CoordinatesOf(size), keyboard.ClientSafePipeHandle, output.ClientSafePipeHandle, 0, out pseudoConsole));
        keyboard.DisposeLocalCopyOfClientHandle();
        output.DisposeLocalCopyOfClientHandle();
        try
        {
            program = StartProgram(command);
        }
        catch
        {
            // Nothing reads the output, and closing the pseudo-console waits for that unless the pipe is gone.
            output.Dispose();
            keyboard.Dispose();
            job.Dispose();
            ClosePseudoConsole(pseudoConsole);
            throw;
        }

        programEnd.SafeWaitHandle = program;
        exitWatch = ThreadPool.RegisterWaitForSingleObject(programEnd, (_, _) => exited.TrySetResult(), state: null, Timeout.Infinite, executeOnlyOnce: true);

        // A thread of its own: a read of an anonymous pipe blocks, and a busy computer gives the thread pool no more threads.
        reading = Task.Factory.StartNew(() => ReadOutput(output), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    /// <inheritdoc/>
    public override int ExitCode => GetExitCodeProcess(program, out uint code) ? (int)code : throw new Win32Exception();

    /// <inheritdoc/>
    protected override Stream Keyboard => keyboard;

    /// <summary>Starts a program in a pseudo-console of its own.</summary>
    /// <param name="command">The program; its standard input is the terminal, so <see cref="ProcessCommand.StandardInput"/> is not used.</param>
    /// <param name="size">The terminal's size.</param>
    /// <returns>The running session.</returns>
    /// <exception cref="Win32Exception">The program could not be started.</exception>
    public static ConPtySession Start(ProcessCommand command, TerminalSize size) => new(command, size);

    /// <inheritdoc/>
    public override Task ResizeAsync(TerminalSize size, CancellationToken cancellation)
    {
        if (exited.Task.IsCompleted)
        {
            throw new InvalidOperationException($"The program exited before the terminal was resized. {DescribeScreen()}");
        }

        ResizeScreen(size);
        Marshal.ThrowExceptionForHR(ResizePseudoConsole(pseudoConsole, CoordinatesOf(size)));
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public override async Task<bool> WaitForExitAsync(TimeSpan timeout, CancellationToken cancellation)
    {
        try
        {
            await exited.Task.WaitAsync(timeout, cancellation);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    /// <inheritdoc/>
    public override Task KillAsync()
    {
        TerminateJobObject(job, KilledExitCode);
        return exited.Task;
    }

    /// <inheritdoc/>
    public override async ValueTask DisposeAsync()
    {
        await KillAsync();
        await WaitForOutputEndAsync();
        exitWatch.Unregister(null);
        programEnd.Dispose();
        job.Dispose();
        await keyboard.DisposeAsync();
        await output.DisposeAsync();
    }

    // The console host outlives the program and holds the output open until the pseudo-console is closed.
    /// <inheritdoc/>
    protected override Task WaitForOutputEndAsync()
    {
        if (!isClosed)
        {
            isClosed = true;
            ClosePseudoConsole(pseudoConsole);
        }

        return reading;
    }

    private static Coordinates CoordinatesOf(TerminalSize size) => new((short)size.Columns, (short)size.Rows);

    private static SafeFileHandle CreateKillingJob()
    {
        SafeFileHandle job = CreateJobObjectW(0, null);
        JobLimits limits = new() { LimitFlags = KillOnJobClose };
        return !job.IsInvalid && SetInformationJobObject(job, ExtendedLimitInformation, ref limits, Marshal.SizeOf<JobLimits>())
            ? job
            : throw new Win32Exception();
    }

    private SafeWaitHandle StartProgram(ProcessCommand command)
    {
        nint size = 0;
        InitializeProcThreadAttributeList(0, 2, 0, ref size);
        nint attributes = Marshal.AllocHGlobal(size);
        nint jobs = Marshal.AllocHGlobal(nint.Size);
        nint environment = Marshal.StringToHGlobalUni(EnvironmentBlockFor(command));
        try
        {
            Marshal.WriteIntPtr(jobs, job.DangerousGetHandle());
            ThrowUnless(InitializeProcThreadAttributeList(attributes, 2, 0, ref size));
            ThrowUnless(UpdateProcThreadAttribute(attributes, 0, PseudoConsoleAttribute, pseudoConsole, nint.Size, 0, 0));
            ThrowUnless(UpdateProcThreadAttribute(attributes, 0, JobListAttribute, jobs, nint.Size, 0, 0));

            // Null standard handles, given explicitly: the program would otherwise get this process's own redirected ones.
            StartupInformation startup = new() { Size = Marshal.SizeOf<StartupInformation>(), Flags = StartWithStandardHandles, Attributes = attributes };
            ThrowUnless(CreateProcessW(
                command.ExecutablePath,
                new StringBuilder(CommandLineOf(command)),
                0,
                0,
                inheritHandles: false,
                ExtendedStartupInformation | UnicodeEnvironment,
                environment,
                command.WorkingDirectory,
                ref startup,
                out StartedProcess started));
            DeleteProcThreadAttributeList(attributes);
            CloseHandle(started.Thread);
            return new SafeWaitHandle(started.Process, ownsHandle: true);
        }
        finally
        {
            Marshal.FreeHGlobal(environment);
            Marshal.FreeHGlobal(jobs);
            Marshal.FreeHGlobal(attributes);
        }
    }

    private static void ThrowUnless(bool succeeded)
    {
        if (!succeeded)
        {
            throw new Win32Exception();
        }
    }

    private static string CommandLineOf(ProcessCommand command) => string.Join(' ', command.Arguments.Prepend(command.ExecutablePath).Select(Quote));

    // Quoting a quotation mark, or a backslash before one, has rules of its own, which no case needs.
    private static string Quote(string word) => word.Contains('"', StringComparison.Ordinal) || word.EndsWith('\\')
        ? throw new ArgumentException($"The argument '{word}' holds a quotation mark or ends with a backslash.", nameof(word))
        : word.Length == 0 || word.Contains(' ', StringComparison.Ordinal) ? $"\"{word}\"" : word;

    private static string EnvironmentBlockFor(ProcessCommand command)
    {
        SortedDictionary<string, string> variables = new(StringComparer.OrdinalIgnoreCase);
        foreach (DictionaryEntry variable in Environment.GetEnvironmentVariables())
        {
            variables[(string)variable.Key] = (string)variable.Value!;
        }

        foreach ((string name, string? value) in command.Environment)
        {
            variables.Remove(name);
            if (value is not null)
            {
                variables.Add(name, value);
            }
        }

        return string.Concat(variables.Select(variable => string.Create(CultureInfo.InvariantCulture, $"{variable.Key}={variable.Value}\0"))) + "\0";
    }

    [DllImport("kernel32.dll")]
    private static extern int CreatePseudoConsole(Coordinates size, SafePipeHandle input, SafePipeHandle output, uint flags, out nint pseudoConsole);

    [DllImport("kernel32.dll")]
    private static extern int ResizePseudoConsole(nint pseudoConsole, Coordinates size);

    [DllImport("kernel32.dll")]
    private static extern void ClosePseudoConsole(nint pseudoConsole);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern SafeFileHandle CreateJobObjectW(nint attributes, string? name);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetInformationJobObject(SafeFileHandle job, int informationClass, ref JobLimits limits, int length);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TerminateJobObject(SafeFileHandle job, uint exitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool InitializeProcThreadAttributeList(nint list, int count, uint flags, ref nint size);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UpdateProcThreadAttribute(nint list, uint flags, nint attribute, nint value, nint size, nint previous, nint returnSize);

    [DllImport("kernel32.dll")]
    private static extern void DeleteProcThreadAttributeList(nint list);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcessW(
        string application,
        StringBuilder commandLine,
        nint processAttributes,
        nint threadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandles,
        uint flags,
        nint environment,
        string workingDirectory,
        ref StartupInformation startup,
        out StartedProcess started);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetExitCodeProcess(SafeWaitHandle process, out uint exitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(nint handle);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Coordinates(short Columns, short Rows);

    // STARTUPINFOEXW
    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInformation
    {
        public int Size;
        public nint Reserved;
        public nint Desktop;
        public nint Title;
        public int X;
        public int Y;
        public int Width;
        public int Height;
        public int ColumnCount;
        public int RowCount;
        public int FillAttribute;
        public uint Flags;
        public short ShowWindow;
        public short ReservedSize;
        public nint ReservedBytes;
        public nint StandardInput;
        public nint StandardOutput;
        public nint StandardError;
        public nint Attributes;
    }

    // PROCESS_INFORMATION
    [StructLayout(LayoutKind.Sequential)]
    private struct StartedProcess
    {
        public nint Process;
        public nint Thread;
        public int ProcessId;
        public int ThreadId;
    }

    // JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    [StructLayout(LayoutKind.Sequential)]
    private struct JobLimits
    {
        public long ProcessTimeLimit;
        public long JobTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSet;
        public nuint MaximumWorkingSet;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
        public ulong ReadOperations;
        public ulong WriteOperations;
        public ulong OtherOperations;
        public ulong ReadBytes;
        public ulong WriteBytes;
        public ulong OtherBytes;
        public nuint ProcessMemoryLimit;
        public nuint JobMemoryLimit;
        public nuint PeakProcessMemory;
        public nuint PeakJobMemory;
    }
}
