using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.SideEffects;

namespace Snip.ProgramStart;

/// <summary>
/// Starts a program on Linux and macOS with the C library's <c>posix_spawn</c>, which takes the file to run and the name the program
/// sees apart, can give it <c>/dev/null</c> or any open file as a stream, and can make it lead a process group. .NET's <c>Process</c>
/// can do none of these. It gets no other open file of this process's that is closed on a start, and <c>SIGPIPE</c>'s usual effect,
/// which .NET turns off in this process. The caller waits for it.
/// </summary>
public static class UnixSpawn
{
    // EINVAL, and from spawn.h, fcntl.h and signal.h; the same on Linux and macOS.
    private const int InvalidArgument = 22;
    private const short SetProcessGroup = 2;
    private const short SetDefaultSignals = 4;
    private const short SetSignalMask = 8;
    private const int ReadAndWrite = 2;
    private const int BrokenPipeSignal = 13;

    // Larger than posix_spawnattr_t (336 bytes), posix_spawn_file_actions_t (80) and sigset_t (128) on Linux; macOS's are smaller.
    private const int NativeStructureSize = 1024;

    /// <summary>Starts a program.</summary>
    /// <param name="request">The program and what it gets.</param>
    /// <param name="processId">Its process ID; 0 when it did not start.</param>
    /// <returns>The system's error number, 0 for none. A text with a NUL in it is <c>EINVAL</c>, as Go answers it.</returns>
    /// <exception cref="SideEffectRefusedException">Programs are refused here; nothing was started.</exception>
    /// <exception cref="EntryPointNotFoundException">The C library cannot start a program in another directory: glibc can from 2.29 on.</exception>
    [ExcludeFromCodeCoverage(Justification = "Starts a real child process, off Windows only; Snip.ProgramStart.IntegrationTests run it.")]
    public static int Start(UnixSpawnRequest request, out int processId)
    {
        ArgumentNullException.ThrowIfNull(request);
        SideEffectGate.ThrowIfProgramRefused(request.Path);
        processId = 0;
        if (UnixSpawnTexts.Of(request) is not UnixSpawnTexts texts)
        {
            return InvalidArgument;
        }

        nint attributes = Marshal.AllocHGlobal(NativeStructureSize);
        nint fileActions = Marshal.AllocHGlobal(NativeStructureSize);
        nint[] arguments = AllocateTexts(texts.Arguments);
        nint[] environment = AllocateTexts(texts.Environment);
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
                error = FirstError(SetAttributes(attributes, request), AddFileActions(fileActions, request, texts.WorkingDirectory));
                error = error != 0 ? error : Spawn(out processId, texts.Path, fileActions, attributes, arguments, environment);
                _ = DestroyFileActions(fileActions);
            }

            _ = DestroyAttributes(attributes);
            return error;
        }
        finally
        {
            Array.ForEach([attributes, fileActions, .. arguments, .. environment], Marshal.FreeHGlobal);
            GC.KeepAlive(request);
        }
    }

    private static int FirstError(params int[] errors) => Array.Find(errors, error => error != 0);

    // The texts and the null that ends the list.
    private static nint[] AllocateTexts(byte[][] texts) => [.. texts.Select(Allocate), 0];

    [ExcludeFromCodeCoverage(Justification = "Used only to start a real child process.")]
    private static nint Allocate(byte[] bytes)
    {
        nint copy = Marshal.AllocHGlobal(bytes.Length);
        Marshal.Copy(bytes, 0, copy, bytes.Length);
        return copy;
    }

    [ExcludeFromCodeCoverage(Justification = "Used only to start a real child process.")]
    private static int SetAttributes(nint attributes, UnixSpawnRequest request)
    {
        byte[] signals = new byte[NativeStructureSize];
        int error = EmptySignals(signals);
        short flags = SetDefaultSignals;
        if (request.BlocksNoSignal)
        {
            error = FirstError(error, SetMask(attributes, signals));
            flags |= SetSignalMask;
        }

        if (request.LeadsNewProcessGroup)
        {
            // Group 0 is a new one with the child's own ID.
            error = FirstError(error, SetGroup(attributes, 0));
            flags |= SetProcessGroup;
        }

        return FirstError(error, AddSignal(signals, BrokenPipeSignal), SetDefaults(attributes, signals), SetFlags(attributes, flags));
    }

    [ExcludeFromCodeCoverage(Justification = "Used only to start a real child process.")]
    private static int AddFileActions(nint fileActions, UnixSpawnRequest request, byte[]? directory)
    {
        int error = directory is null ? 0 : AddChangeDirectory(fileActions, directory);
        for (int descriptor = 0; descriptor < request.Streams.Count; descriptor++)
        {
            if (request.Streams[descriptor] is SafeHandle handle)
            {
                error = FirstError(error, AddDuplicate(fileActions, (int)handle.DangerousGetHandle(), descriptor));
            }
        }

        if (request.StreamsAreNullDevice)
        {
            byte[] nullDevice = "/dev/null\0"u8.ToArray();
            for (int descriptor = 0; descriptor < 3; descriptor++)
            {
                error = FirstError(error, AddOpen(fileActions, descriptor, nullDevice, ReadAndWrite, 0));
            }
        }

        return error;
    }

    [DllImport("libc", EntryPoint = "posix_spawn")]
    private static extern int Spawn(out int processId, byte[] path, nint fileActions, nint attributes, nint[] arguments, nint[] environment);

    [DllImport("libc", EntryPoint = "posix_spawnattr_init")]
    private static extern int InitializeAttributes(nint attributes);

    [DllImport("libc", EntryPoint = "posix_spawnattr_destroy")]
    private static extern int DestroyAttributes(nint attributes);

    [DllImport("libc", EntryPoint = "posix_spawnattr_setflags")]
    private static extern int SetFlags(nint attributes, short flags);

    [DllImport("libc", EntryPoint = "posix_spawnattr_setpgroup")]
    private static extern int SetGroup(nint attributes, int processGroup);

    [DllImport("libc", EntryPoint = "posix_spawnattr_setsigdefault")]
    private static extern int SetDefaults(nint attributes, byte[] signals);

    [DllImport("libc", EntryPoint = "posix_spawnattr_setsigmask")]
    private static extern int SetMask(nint attributes, byte[] signals);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_init")]
    private static extern int InitializeFileActions(nint fileActions);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_destroy")]
    private static extern int DestroyFileActions(nint fileActions);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_adddup2")]
    private static extern int AddDuplicate(nint fileActions, int descriptor, int newDescriptor);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_addopen")]
    private static extern int AddOpen(nint fileActions, int descriptor, byte[] path, int flags, uint mode);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_addchdir_np")]
    private static extern int AddChangeDirectory(nint fileActions, byte[] directory);

    [DllImport("libc", EntryPoint = "sigemptyset")]
    private static extern int EmptySignals(byte[] signals);

    [DllImport("libc", EntryPoint = "sigaddset")]
    private static extern int AddSignal(byte[] signals, int signal);
}
