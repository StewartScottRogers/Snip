using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Snip.SideEffects;

namespace Snip.ProgramStart;

/// <summary>
/// Starts a program on Windows with <c>CreateProcessW</c> and an application name, which takes the file to run and the name the program sees
/// apart. .NET's <c>Process</c> has one text for both. The caller waits for it.
/// <para>
/// The program gets its three standard streams and no other handle. As in <c>snip data</c>'s start (ADR-0453), no stream is ever inheritable in
/// this process: the program is created suspended with an inheritable placeholder for each, which is then replaced, in the new process, by the
/// stream. A program that another thread starts meanwhile can inherit only placeholders, which hold no pipe open.
/// </para>
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Starts a real child process, on Windows only; Snip.ProgramStart.IntegrationTests run it.")]
public static class WindowsSpawn
{
    private const int StandardInput = -10;
    private const int StandardOutput = -11;
    private const int StandardError = -12;
    private const int SameAccess = 2;
    private const int CloseSource = 1;
    private const int Suspended = 4;
    private const int CreateNewProcessGroup = 0x200;
    private const int UseStandardHandles = 0x100;
    private const int UnicodeEnvironment = 0x400;
    private const int ExtendedStartupInfo = 0x80000;
    private const nint HandleListAttribute = 0x20002;

    // How many copies may miss a placeholder's place beyond what its number asks for (ADR-0471).
    private const int CopiesToSpare = 1000;

    /// <summary>Starts a program.</summary>
    /// <param name="request">The program and what it gets.</param>
    /// <returns>The running program.</returns>
    /// <exception cref="SideEffectRefusedException">Programs are refused here; nothing was started.</exception>
    /// <exception cref="ArgumentException">The path has no directory, or a text has a NUL, which would cut it short; nothing was started.</exception>
    /// <exception cref="Win32Exception">The system did not start it.</exception>
    public static SpawnedProgram Start(WindowsSpawnRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        SideEffectGate.ThrowIfProgramRefused(request.Path);
        ThrowIfUnfit(request);
        AnonymousPipeServerStream? input = request.RedirectsInput ? new(PipeDirection.Out) : null;
        AnonymousPipeServerStream? output = request.RedirectsOutput ? new(PipeDirection.In, HandleInheritability.None, request.OutputPipeBytes) : null;
        AnonymousPipeServerStream? error = request.RedirectsError ? new(PipeDirection.In) : null;
        try
        {
            nint[] streams = [EndFor(input, request, 0, StandardInput), EndFor(output, request, 1, StandardOutput), EndFor(error, request, 2, StandardError)];
            Process process = Start(request, streams);

            // The program has its own copies now; ours would keep each pipe from ever ending.
            input?.DisposeLocalCopyOfClientHandle();
            output?.DisposeLocalCopyOfClientHandle();
            error?.DisposeLocalCopyOfClientHandle();
            return new SpawnedProgram(RunningProgram.Of(process), input, output, error);
        }
        catch
        {
            input?.Dispose();
            output?.Dispose();
            error?.Dispose();
            throw;
        }
    }

    // Without a directory the system would take the file from the current one.
    private static void ThrowIfUnfit(WindowsSpawnRequest request)
    {
        if (!request.Path.AsSpan().ContainsAny(@":\/"))
        {
            throw new ArgumentException("The program's path has no directory.", nameof(request));
        }

        // A NUL in a variable would end it early and make the rest of it another variable.
        IEnumerable<string> variables = request.AddedVariables.SelectMany(variable => new[] { variable.Key, variable.Value });
        if (string.Concat(variables.Prepend(request.Path).Append(request.CommandLine).Append(request.WorkingDirectory)).Contains('\0'))
        {
            throw new ArgumentException("A text holds a NUL.", nameof(request));
        }
    }

    private static int FlagsFor(WindowsSpawnRequest request) =>
        Suspended | UnicodeEnvironment | ExtendedStartupInfo | (request.LeadsNewProcessGroup ? CreateNewProcessGroup : 0);

    private static nint EndFor(AnonymousPipeServerStream? pipe, WindowsSpawnRequest request, int index, int standardHandle) =>
        pipe?.ClientSafePipeHandle.DangerousGetHandle() ?? request.Streams.ElementAtOrDefault(index)?.DangerousGetHandle() ?? GetStdHandle(standardHandle);

    private static Process Start(WindowsSpawnRequest request, nint[] streams)
    {
        nint[] placeholders = new nint[streams.Length];
        using ManualResetEvent nothing = new(initialState: false);
        try
        {
            for (int index = 0; index < streams.Length; index++)
            {
                placeholders[index] = IsOpen(streams[index]) ? Copy(nothing.SafeWaitHandle.DangerousGetHandle(), GetCurrentProcess()) : 0;
            }

            return Create(request, streams, placeholders);
        }
        finally
        {
            Array.ForEach(placeholders, Close);
        }
    }

    private static Process Create(WindowsSpawnRequest request, nint[] streams, nint[] placeholders)
    {
        // Only these handles go to the program, whatever else this process has open for its children.
        nint[] handles = [.. placeholders.Where(IsOpen)];
        GCHandle pinnedHandles = GCHandle.Alloc(handles, GCHandleType.Pinned);
        nint attributes = 0;
        nint block = request.AddedVariables.Count == 0
            ? 0
            : Marshal.StringToHGlobalUni(WindowsSpawnTexts.EnvironmentBlockOf(Environment.GetEnvironmentVariables(), request.AddedVariables));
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
                request.Path, [.. request.CommandLine, '\0'], 0, 0, inheritHandles: true, FlagsFor(request), block,
                request.WorkingDirectory, ref startup, out ProcessInformation started));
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

    // Gives the process its streams and finds it while it cannot end yet, then lets it run. A process that did not get that far is ended.
    private static Process Run(ProcessInformation started, nint[] streams, nint[] placeholders)
    {
        try
        {
            // A handle's number is four times its place in the table.
            nint mostCopies = (placeholders.Max() / 4) + CopiesToSpare;
            for (int index = 0; index < streams.Length; index++)
            {
                ReplacePlaceholder(started.Process, placeholders[index], streams[index], mostCopies);
            }

            Process process = Process.GetProcessById(started.ProcessId);
            _ = process.SafeHandle;
            ThrowIfFailed(ResumeThread(started.Thread) != -1);
            return process;
        }
        catch
        {
            _ = TerminateProcess(started.Process, 1);
            throw;
        }
        finally
        {
            Close(started.Thread);
            Close(started.Process);
        }
    }

    // Puts a stream in the place of a placeholder in a process that does not run yet: under the same number, which the process already has as that of its stream.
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
            throw new Win32Exception("The program could not be given its standard streams.");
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

        int error = Marshal.GetLastPInvokeError();
        Marshal.FreeHGlobal(attributes);
        throw new Win32Exception(error);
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
            throw new Win32Exception(Marshal.GetLastPInvokeError());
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
