using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Miller;

/// <summary>
/// Starts a program on Windows whose standard input is an open file and whose standard output is read, as Go's <c>os.StartProcess</c>
/// does. The BCL cannot: <see cref="Process"/> gives a child a pipe or this process's own input, and a command such as
/// <c>set /p x= &amp; more</c> reads a pipe and a file differently (ADR-0321).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Starts a real child process, on Windows only; Snip.Conformance.Miller.IntegrationTests run it.")]
internal static class WindowsCommandStart
{
    private const int StandardInput = -10;
    private const int StandardError = -12;
    private const int SameAccess = 2;
    private const int UseStandardHandles = 0x100;
    private const int UnicodeEnvironment = 0x400;
    private const int ExtendedStartupInfo = 0x80000;
    private const nint HandleListAttribute = 0x20002;
    private const uint GenericRead = 0x80000000;
    private const int ShareAll = 7;
    private const int OpenExisting = 3;
    private const int BackupSemantics = 0x2000000;

    /// <summary>Starts the program with this process's standard error.</summary>
    /// <param name="program">Its path. No directory is searched for it.</param>
    /// <param name="commandLine">The command line, the program's name included.</param>
    /// <param name="environment">All its variables.</param>
    /// <param name="input">Its standard input, or <see langword="null"/> for this process's own.</param>
    /// <returns>What it writes.</returns>
    /// <exception cref="IOException">It did not start; the message is the system's.</exception>
    public static StartedCommandOutput Start(string program, string commandLine, IDictionary<string, string?> environment, SafeHandle? input)
    {
        AnonymousPipeServerStream output = new(PipeDirection.In, HandleInheritability.None);
        try
        {
            nint inherited = Inheritable(input?.DangerousGetHandle() ?? GetStdHandle(StandardInput));
            nint written = Inheritable(output.ClientSafePipeHandle.DangerousGetHandle());
            nint error = Inheritable(GetStdHandle(StandardError));
            try
            {
                Process? process = Start(program, commandLine, environment, [inherited, written, error]);
                return new StartedCommandOutput(output, time => process?.WaitForExit(time) ?? true, () => process?.Kill(entireProcessTree: true));
            }
            finally
            {
                Close(inherited);
                Close(written);
                Close(error);
                output.DisposeLocalCopyOfClientHandle();
                GC.KeepAlive(input);
            }
        }
        catch
        {
            output.Dispose();
            throw;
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

    private static Process? Start(string program, string commandLine, IDictionary<string, string?> environment, nint[] streams)
    {
        // Only these handles go to the program, whatever else this process has open for its children.
        nint[] handles = [.. streams.Where(IsOpen).Distinct()];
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
                Input = streams[0],
                Output = streams[1],
                Error = streams[2],
                Attributes = attributes,
            };
            ThrowIfFailed(CreateProcess(
                program, [.. commandLine, '\0'], 0, 0, inheritHandles: true, UnicodeEnvironment | ExtendedStartupInfo, block, null, ref startup, out ProcessInformation started));
            return Find(started);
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

    /// <summary>Gives the started process, whose number cannot be another's while its handle is open.</summary>
    private static Process? Find(ProcessInformation started)
    {
        try
        {
            Process process = Process.GetProcessById(started.ProcessId);
            _ = process.SafeHandle;
            return process;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return null; // It has ended.
        }
        finally
        {
            Close(started.Thread);
            Close(started.Process);
        }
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

    private static nint Inheritable(nint handle)
    {
        if (!IsOpen(handle))
        {
            return 0;
        }

        ThrowIfFailed(DuplicateHandle(GetCurrentProcess(), handle, GetCurrentProcess(), out nint duplicate, 0, inheritHandle: true, SameAccess));
        return duplicate;
    }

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
