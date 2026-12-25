using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.Gdu.Scanner;
using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Processes;

/// <summary>
/// Starts a program on Linux and macOS with <c>/dev/null</c> as its three streams, as Go's <c>Cmd.Start</c> does, through the C
/// library's <c>posix_spawn</c>. <c>Process.Start</c> cannot: it gives pipes, which break when snip ends and with them a
/// program still writing to them, and it changes an argument that is not UTF-8 into the name of another file (ADR-0312).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Starts real child processes, on Linux and macOS only.")]
internal static class UnixDetachedProcess
{
    // From spawn.h and fcntl.h; the same on Linux and macOS.
    private const short SetDefaultSignals = 4;
    private const short SetSignalMask = 8;
    private const int ReadAndWrite = 2;
    private const int BrokenPipeSignal = 13;

    // Larger than posix_spawnattr_t (336 bytes), posix_spawn_file_actions_t (80) and sigset_t (128) on Linux; macOS's are smaller.
    private const int NativeStructureSize = 1024;

    /// <summary>Starts a program and does not wait for it.</summary>
    /// <param name="path">Its path; <c>PATH</c> is not searched.</param>
    /// <param name="request">Its arguments and variables.</param>
    /// <returns>The system's error number, 0 for none.</returns>
    public static int Start(string path, ChildProcessRequest request)
    {
        nint attributes = Marshal.AllocHGlobal(NativeStructureSize);
        nint fileActions = Marshal.AllocHGlobal(NativeStructureSize);
        nint[] arguments = [.. request.Arguments.Prepend(request.Program).Select(Allocate), 0];
        nint[] environment = [.. EnvironmentOf(request).Select(Allocate), 0];
        try
        {
            int error = InitializeAttributes(attributes);
            if (error != 0)
            {
                return error;
            }

            error = InitializeFileActions(fileActions);
            if (error == 0)
            {
                error = Prepare(attributes, fileActions);
                error = error != 0 ? error : Spawn(out _, PathBytes.NullTerminated(path), fileActions, attributes, arguments, environment);
                _ = DestroyFileActions(fileActions);
            }

            _ = DestroyAttributes(attributes);
            return error;
        }
        finally
        {
            Array.ForEach([attributes, fileActions, .. arguments, .. environment], Marshal.FreeHGlobal);
        }
    }

    // SIGPIPE gets its usual effect back, which .NET turns off in this process, and no signal stays blocked.
    private static int Prepare(nint attributes, nint fileActions)
    {
        byte[] signals = new byte[NativeStructureSize];
        byte[] nullDevice = PathBytes.NullTerminated("/dev/null");
        int[] errors =
        [
            EmptySignals(signals),
            SetMask(attributes, signals),
            AddSignal(signals, BrokenPipeSignal),
            SetDefaults(attributes, signals),
            SetFlags(attributes, SetDefaultSignals | SetSignalMask),
            AddOpen(fileActions, 0, nullDevice, ReadAndWrite, 0),
            AddOpen(fileActions, 1, nullDevice, ReadAndWrite, 0),
            AddOpen(fileActions, 2, nullDevice, ReadAndWrite, 0),
        ];
        return Array.Find(errors, error => error != 0);
    }

    private static IEnumerable<string> EnvironmentOf(ChildProcessRequest request) => Environment.GetEnvironmentVariables()
        .Cast<DictionaryEntry>()
        .Where(variable => !request.Variables.ContainsKey((string)variable.Key))
        .Select(variable => $"{variable.Key}={variable.Value}")
        .Concat(request.Variables.Select(variable => $"{variable.Key}={variable.Value}"));

    private static nint Allocate(string text)
    {
        byte[] bytes = PathBytes.NullTerminated(text);
        nint copy = Marshal.AllocHGlobal(bytes.Length);
        Marshal.Copy(bytes, 0, copy, bytes.Length);
        return copy;
    }

    [DllImport("libc", EntryPoint = "posix_spawn")]
    private static extern int Spawn(out int processId, byte[] path, nint fileActions, nint attributes, nint[] arguments, nint[] environment);

    [DllImport("libc", EntryPoint = "posix_spawnattr_init")]
    private static extern int InitializeAttributes(nint attributes);

    [DllImport("libc", EntryPoint = "posix_spawnattr_destroy")]
    private static extern int DestroyAttributes(nint attributes);

    [DllImport("libc", EntryPoint = "posix_spawnattr_setflags")]
    private static extern int SetFlags(nint attributes, short flags);

    [DllImport("libc", EntryPoint = "posix_spawnattr_setsigdefault")]
    private static extern int SetDefaults(nint attributes, byte[] signals);

    [DllImport("libc", EntryPoint = "posix_spawnattr_setsigmask")]
    private static extern int SetMask(nint attributes, byte[] signals);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_init")]
    private static extern int InitializeFileActions(nint fileActions);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_destroy")]
    private static extern int DestroyFileActions(nint fileActions);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_addopen")]
    private static extern int AddOpen(nint fileActions, int descriptor, byte[] path, int flags, uint mode);

    [DllImport("libc", EntryPoint = "sigemptyset")]
    private static extern int EmptySignals(byte[] signals);

    [DllImport("libc", EntryPoint = "sigaddset")]
    private static extern int AddSignal(byte[] signals, int signal);
}
