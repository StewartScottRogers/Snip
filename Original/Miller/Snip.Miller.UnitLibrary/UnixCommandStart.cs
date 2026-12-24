using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Miller;

/// <summary>
/// Starts a program on Linux and macOS with the C library's <c>posix_spawn</c> and open files or pipes as its standard streams, as Go's
/// <c>os.StartProcess</c> does. <see cref="Process"/> cannot: it gives a child a pipe or this process's own input, and leaves <c>SIGPIPE</c>
/// ignored in it, so that <c>yes</c> complains when nobody reads on where it should end quietly (ADR-0321, ADR-0359).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Starts a real child process, off Windows only; Snip.Conformance.Miller.IntegrationTests run it.")]
internal static class UnixCommandStart
{
    // From spawn.h and signal.h; the same on Linux and macOS.
    private const short SetDefaultSignals = 4;
    private const int BrokenPipeSignal = 13;
    private const int InterruptedCall = 4;

    // Larger than posix_spawnattr_t (336 bytes), posix_spawn_file_actions_t (80) and sigset_t (128) on Linux; macOS's are smaller.
    private const int NativeStructureSize = 1024;

    /// <summary>Starts the program. It does not get the signal settings of this process, which stay as they are.</summary>
    /// <param name="program">Its path. No directory is searched for it.</param>
    /// <param name="arguments">Its arguments, from its name on.</param>
    /// <param name="environment">All its variables.</param>
    /// <param name="streams">Its standard input, output and error, each <see langword="null"/> for this process's own.</param>
    /// <param name="directory">The directory it runs in, or <see langword="null"/> for this process's own.</param>
    /// <returns>The started program.</returns>
    /// <exception cref="IOException">It did not start; the message is the system's.</exception>
    /// <exception cref="EntryPointNotFoundException">The C library cannot start a program in another directory: glibc can from 2.29 on.</exception>
    public static StartedProgram Start(string program, IReadOnlyList<string> arguments, IDictionary<string, string?> environment, StandardHandles streams, string? directory = null)
    {
        int processId = Spawn(program, arguments, [.. environment.Select(variable => $"{variable.Key}={variable.Value}")], streams, directory);
        TaskCompletionSource<int?> ended = new();
        new Thread(() => ended.SetResult(WaitForEnd(processId))) { IsBackground = true }.Start();
        return new StartedProgram(ended.Task.Wait, () => ended.Task.IsCompleted ? ended.Task.Result : null, () => KillTree(processId, ended.Task));
    }

    /// <summary>Opens a directory, which <see cref="File"/> refuses and Go does not: the command then fails to read it.</summary>
    /// <param name="path">The directory.</param>
    /// <returns>The handle.</returns>
    /// <exception cref="IOException">It cannot be opened; the message is Go's.</exception>
    public static SafeFileHandle OpenDirectory(string path)
    {
        int descriptor = Open(path, 0);
        return descriptor < 0 ? throw new IOException($"open {path}: permission denied") : new SafeFileHandle(descriptor, ownsHandle: true);
    }

    private static int Spawn(string program, IReadOnlyList<string> arguments, IReadOnlyList<string> environment, StandardHandles streams, string? directory)
    {
        nint attributes = Marshal.AllocHGlobal(NativeStructureSize);
        nint fileActions = Marshal.AllocHGlobal(NativeStructureSize);
        nint[] argumentTexts = AllocateTexts(arguments);
        nint[] environmentTexts = AllocateTexts(environment);
        try
        {
            ThrowIfFailed(InitializeAttributes(attributes));
            ThrowIfFailed(InitializeFileActions(fileActions));
            byte[] signals = new byte[NativeStructureSize];
            _ = EmptySignals(signals);
            _ = AddSignal(signals, BrokenPipeSignal);
            ThrowIfFailed(SetDefaults(attributes, signals));
            ThrowIfFailed(SetFlags(attributes, SetDefaultSignals));
            if (directory is not null)
            {
                ThrowIfFailed(AddChangeDirectory(fileActions, directory));
            }

            SafeHandle?[] handles = [streams.Input, streams.Output, streams.Error];
            for (int descriptor = 0; descriptor < handles.Length; descriptor++)
            {
                if (handles[descriptor] is SafeHandle handle)
                {
                    ThrowIfFailed(AddDuplicate(fileActions, (int)handle.DangerousGetHandle(), descriptor));
                }
            }

            ThrowIfFailed(Spawn(out int processId, program, fileActions, attributes, argumentTexts, environmentTexts));
            _ = DestroyFileActions(fileActions);
            _ = DestroyAttributes(attributes);
            return processId;
        }
        finally
        {
            Array.ForEach(argumentTexts, Marshal.FreeCoTaskMem);
            Array.ForEach(environmentTexts, Marshal.FreeCoTaskMem);
            Marshal.FreeHGlobal(fileActions);
            Marshal.FreeHGlobal(attributes);
            GC.KeepAlive(streams);
        }
    }

    /// <summary>Waits for the program and takes its end from the system, which keeps no zombie then.</summary>
    /// <returns>Its exit code, or 128 and the number of the signal that ended it.</returns>
    private static int? WaitForEnd(int processId)
    {
        int status;
        while (WaitForProcess(processId, out status, 0) < 0)
        {
            if (Marshal.GetLastPInvokeError() != InterruptedCall)
            {
                return null;
            }
        }

        int signal = status & 0x7F;
        return signal == 0 ? (status >> 8) & 0xFF : 128 + signal;
    }

    private static void KillTree(int processId, Task ended)
    {
        if (ended.IsCompleted)
        {
            return; // The number may be another program's by now.
        }

        using Process process = Process.GetProcessById(processId);
        process.Kill(entireProcessTree: true);
    }

    /// <summary>The texts, and the null that ends the list.</summary>
    private static nint[] AllocateTexts(IReadOnlyList<string> texts) => [.. texts.Select(Marshal.StringToCoTaskMemUTF8), 0];

    private static void ThrowIfFailed(int error)
    {
        if (error != 0)
        {
            throw new IOException(new Win32Exception(error).Message);
        }
    }

    [DllImport("libc", EntryPoint = "open")]
    private static extern int Open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags);

    [DllImport("libc", EntryPoint = "waitpid", SetLastError = true)]
    private static extern int WaitForProcess(int processId, out int status, int options);

    [DllImport("libc", EntryPoint = "posix_spawn")]
    private static extern int Spawn(out int processId, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, nint fileActions, nint attributes, nint[] arguments, nint[] environment);

    [DllImport("libc", EntryPoint = "posix_spawnattr_init")]
    private static extern int InitializeAttributes(nint attributes);

    [DllImport("libc", EntryPoint = "posix_spawnattr_destroy")]
    private static extern int DestroyAttributes(nint attributes);

    [DllImport("libc", EntryPoint = "posix_spawnattr_setflags")]
    private static extern int SetFlags(nint attributes, short flags);

    [DllImport("libc", EntryPoint = "posix_spawnattr_setsigdefault")]
    private static extern int SetDefaults(nint attributes, byte[] signals);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_init")]
    private static extern int InitializeFileActions(nint fileActions);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_destroy")]
    private static extern int DestroyFileActions(nint fileActions);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_adddup2")]
    private static extern int AddDuplicate(nint fileActions, int descriptor, int newDescriptor);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_addchdir_np")]
    private static extern int AddChangeDirectory(nint fileActions, [MarshalAs(UnmanagedType.LPUTF8Str)] string directory);

    [DllImport("libc", EntryPoint = "sigemptyset")]
    private static extern int EmptySignals(byte[] signals);

    [DllImport("libc", EntryPoint = "sigaddset")]
    private static extern int AddSignal(byte[] signals, int signal);
}
