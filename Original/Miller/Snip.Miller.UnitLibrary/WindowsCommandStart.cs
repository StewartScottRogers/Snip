using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Miller;

/// <summary>
/// Starts a program on Windows with open files or pipes as its standard streams, as Go's <c>os.StartProcess</c>
/// does. The BCL cannot: <see cref="Process"/> gives a child a pipe or this process's own input, and a command such as
/// <c>set /p x= &amp; more</c> reads a pipe and a file differently (ADR-0321).
/// <para>
/// The program gets these three streams and no other handle, and nothing else gets them: they are never inheritable in this process. A program
/// that another thread starts at that moment, also the .NET API's caller with <see cref="Process"/>, can inherit only placeholders, and they
/// hold nothing open (ADR-0453). What a caller makes inheritable itself, such as a pipe for a program of its own, is out of reach here:
/// every program that <see cref="Process"/> starts meanwhile inherits it, also those of the DSL's <c>system</c> and <c>exec</c>.
/// </para>
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Starts a real child process, on Windows only; Snip.Conformance.Miller.IntegrationTests run it.")]
internal static class WindowsCommandStart
{
    private const int StandardInput = -10;
    private const int StandardOutput = -11;
    private const int StandardError = -12;
    private const int SameAccess = 2;
    private const int CloseSource = 1;
    private const int Suspended = 4;
    private const int UseStandardHandles = 0x100;
    private const int UnicodeEnvironment = 0x400;
    private const int ExtendedStartupInfo = 0x80000;
    private const nint HandleListAttribute = 0x20002;
    private const uint GenericRead = 0x80000000;
    private const int ShareAll = 7;
    private const int OpenExisting = 3;
    private const int BackupSemantics = 0x2000000;

    /// <summary>
    /// How many copies of a stream may be made beyond one for each number up to the largest placeholder's, to get one with a placeholder's number.
    /// Windows mostly gives that number to the first copy, and now and then only after every other free one of the command's handle table, which
    /// reaches a little past the largest placeholder's (ADR-0471).
    /// </summary>
    private const int CopiesToSpare = 1000;

    /// <summary>Starts the program.</summary>
    /// <param name="program">Its path. No directory is searched for it.</param>
    /// <param name="commandLine">The command line, the program's name included.</param>
    /// <param name="environment">All its variables.</param>
    /// <param name="streams">Its standard input, output and error, each <see langword="null"/> for this process's own.</param>
    /// <param name="beforeStart">Called when all that the program could inherit is inheritable, just before it starts; a test starts another program then.</param>
    /// <param name="directory">The directory it starts in; <see langword="null"/> for this process's own.</param>
    /// <returns>The started program.</returns>
    /// <exception cref="IOException">It did not start; the message is the system's.</exception>
    public static StartedProgram Start(
        string program, string commandLine, IDictionary<string, string?> environment, StandardHandles streams, Action? beforeStart = null, string? directory = null)
    {
        nint[] own = [HandleOr(streams.Input, StandardInput), HandleOr(streams.Output, StandardOutput), HandleOr(streams.Error, StandardError)];
        nint[] placeholders = new nint[own.Length];
        using ManualResetEvent nothing = new(initialState: false);
        try
        {
            for (int index = 0; index < own.Length; index++)
            {
                placeholders[index] = IsOpen(own[index]) ? InheritableCopy(nothing.SafeWaitHandle) : 0;
            }

            beforeStart?.Invoke();
            return Start(program, commandLine, environment, own, placeholders, directory);
        }
        finally
        {
            Array.ForEach(placeholders, Close);
            GC.KeepAlive(streams);
        }
    }

    /// <summary>Opens a directory, which <see cref="File"/> refuses and Go does not: the command then fails to read it.</summary>
    /// <param name="path">The directory.</param>
    /// <returns>The handle.</returns>
    /// <exception cref="IOException">It cannot be opened; the message is Go's.</exception>
    public static SafeFileHandle OpenDirectory(string path)
    {
        SafeFileHandle directory = CreateFile(path, GenericRead, ShareAll, 0, OpenExisting, BackupSemantics, 0);
        return directory.IsInvalid ? throw new IOException($"open {path}: {Marshal.GetLastPInvokeErrorMessage()}") : directory;
    }

    private static StartedProgram Start(string program, string commandLine, IDictionary<string, string?> environment, nint[] streams, nint[] placeholders, string? directory)
    {
        // Only these handles go to the program, whatever else this process has open for its children.
        nint[] handles = [.. placeholders.Where(IsOpen)];
        GCHandle pinnedHandles = GCHandle.Alloc(handles, GCHandleType.Pinned);
        nint attributes = 0;
        nint block = Marshal.StringToHGlobalUni(string.Concat(
            environment.OrderBy(variable => variable.Key, StringComparer.OrdinalIgnoreCase).Select(variable => $"{variable.Key}={variable.Value}\0")) + "\0");
        try
        {
            attributes = HandleList(pinnedHandles.AddrOfPinnedObject(), handles.Length * nint.Size);
            StartupInfo startup = new()
            {
                Size = Marshal.SizeOf<StartupInfo>(),
                Flags = UseStandardHandles,
                Input = placeholders[0],
                Output = placeholders[1],
                Error = placeholders[2],
                Attributes = attributes,
            };
            ThrowIfFailed(CreateProcess(
                program, [.. commandLine, '\0'], 0, 0, inheritHandles: true, Suspended | UnicodeEnvironment | ExtendedStartupInfo, block, directory, ref startup, out ProcessInformation started));
            return Run(started, streams, placeholders);
        }
        finally
        {
            if (attributes != 0)
            {
                DeleteProcThreadAttributeList(attributes);
                Marshal.FreeHGlobal(attributes);
            }

            Marshal.FreeHGlobal(block);
            pinnedHandles.Free();
        }
    }

    /// <summary>Gives the process its streams and its job, lets it run, and finds it: its number cannot be another's while its handle is open.</summary>
    private static StartedProgram Run(ProcessInformation started, nint[] streams, nint[] placeholders)
    {
        WindowsProcessJob? job = null;
        Process? process = null;
        try
        {
            try
            {
                // A handle's number is four times its place in the table.
                nint mostCopies = (placeholders.Max() / 4) + CopiesToSpare;
                for (int index = 0; index < streams.Length; index++)
                {
                    ReplacePlaceholder(started.Process, placeholders[index], streams[index], mostCopies);
                }

                // Before it runs, so that all it starts is in the job (ADR-0513).
                job = WindowsProcessJob.Holding(started.Process);

                // Found before it can end, or a program that ends at once would give no exit code.
                process = Process.GetProcessById(started.ProcessId);
                _ = process.SafeHandle;
                ThrowIfFailed(ResumeThread(started.Thread) != -1);
            }
            catch
            {
                _ = TerminateProcess(started.Process, 1);
                throw;
            }

            return Started(process, job);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return Started(null, job); // It has ended, though what it started may not have.
        }
        finally
        {
            Close(started.Thread);
            Close(started.Process);
        }
    }

    /// <summary>Puts a stream in the place of a placeholder in a process that does not run yet: under the same number, which the process already has as that of its stream.</summary>
    private static void ReplacePlaceholder(nint process, nint placeholder, nint stream, nint mostCopies)
    {
        if (!IsOpen(placeholder))
        {
            return;
        }

        CloseIn(process, placeholder);
        List<nint> otherCopies = [];
        nint copy = Copy(stream, process);
        while (copy != placeholder && otherCopies.Count < mostCopies)
        {
            otherCopies.Add(copy);
            copy = Copy(stream, process);
        }

        if (copy != placeholder)
        {
            throw new IOException("The program could not be given its standard streams.");
        }

        otherCopies.ForEach(other => CloseIn(process, other));
    }

    private static nint Copy(nint handle, nint process)
    {
        ThrowIfFailed(DuplicateHandle(GetCurrentProcess(), handle, process, out nint copy, 0, inheritHandle: true, SameAccess));
        return copy;
    }

    private static void CloseIn(nint process, nint handle)
    {
        ThrowIfFailed(DuplicateHandle(process, handle, GetCurrentProcess(), out nint moved, 0, inheritHandle: false, SameAccess | CloseSource));
        Close(moved);
    }

    private static nint HandleList(nint handles, nint size)
    {
        nint length = 0;
        _ = InitializeProcThreadAttributeList(0, 1, 0, ref length);
        nint attributes = Marshal.AllocHGlobal(length);
        if (InitializeProcThreadAttributeList(attributes, 1, 0, ref length))
        {
            if (UpdateProcThreadAttribute(attributes, 0, HandleListAttribute, handles, size, 0, 0))
            {
                return attributes;
            }
        }

        string message = Marshal.GetLastPInvokeErrorMessage();
        Marshal.FreeHGlobal(attributes);
        throw new IOException(message);
    }

    private static StartedProgram Started(Process? process, WindowsProcessJob? job) =>
        new(
            time => process?.WaitForExit(time) ?? true,
            () => process?.ExitCode,
            () =>
            {
                job?.Terminate();
                process?.Kill(entireProcessTree: true);
            });

    private static nint HandleOr(SafeHandle? handle, int standardHandle) => handle?.DangerousGetHandle() ?? GetStdHandle(standardHandle);

    private static nint InheritableCopy(SafeHandle handle) => Copy(handle.DangerousGetHandle(), GetCurrentProcess());

    private static bool IsOpen(nint handle) => handle is not (0 or -1);

    private static void Close(nint handle)
    {
        if (handle != 0)
        {
            _ = CloseHandle(handle);
        }
    }

    private static void ThrowIfFailed(bool succeeded)
    {
        if (!succeeded)
        {
            throw new IOException(Marshal.GetLastPInvokeErrorMessage());
        }
    }

    [DllImport("kernel32.dll")]
    private static extern nint GetStdHandle(int standardHandle);

    [DllImport("kernel32.dll")]
    private static extern nint GetCurrentProcess();

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(nint handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern int ResumeThread(nint thread);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TerminateProcess(nint process, int exitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DuplicateHandle(
        nint sourceProcess, nint source, nint targetProcess, out nint target, int access, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, int options);

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string path, uint access, int share, nint security, int disposition, int flags, nint template);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool InitializeProcThreadAttributeList(nint attributes, int count, int flags, ref nint size);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UpdateProcThreadAttribute(nint attributes, int flags, nint attribute, nint value, nint size, nint previous, nint returnedSize);

    [DllImport("kernel32.dll")]
    private static extern void DeleteProcThreadAttributeList(nint attributes);

    [DllImport("kernel32.dll", EntryPoint = "CreateProcessW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcess(
        string program,
        char[] commandLine,
        nint processSecurity,
        nint threadSecurity,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandles,
        int flags,
        nint environment,
        string? directory,
        ref StartupInfo startup,
        out ProcessInformation started);

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfo
    {
        public int Size;
        public nint Reserved;
        public nint Desktop;
        public nint Title;
        public int X;
        public int Y;
        public int Width;
        public int Height;
        public int WidthInCharacters;
        public int HeightInCharacters;
        public int FillAttribute;
        public int Flags;
        public short ShowWindow;
        public short ReservedSize;
        public nint ReservedBytes;
        public nint Input;
        public nint Output;
        public nint Error;
        public nint Attributes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation
    {
        public nint Process;
        public nint Thread;
        public int ProcessId;
        public int ThreadId;
    }
}
