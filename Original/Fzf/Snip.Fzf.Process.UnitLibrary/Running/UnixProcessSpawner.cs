using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// Starts a program in a process group of its own with the C library's <c>posix_spawn</c>, as fzf's <c>Setpgid</c> does.
/// The BCL cannot: <c>Process.Start</c> has no such option on Unix, and it returns after the program has begun, when
/// <c>setpgid</c> no longer works on it.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Starts real processes; Snip.Fzf.Process.IntegrationTests run it.")]
internal static class UnixProcessSpawner
{
    // From spawn.h; the same on Linux and macOS.
    private const short SetProcessGroup = 2;
    private const short SetDefaultSignals = 4;
    private const short SetSignalMask = 8;
    private const int BrokenPipeSignal = 13;

    // Larger than posix_spawnattr_t (336 bytes), posix_spawn_file_actions_t (80) and sigset_t (128) on Linux; macOS's are smaller.
    private const int NativeStructureSize = 1024;

    /// <summary>
    /// Starts a program as the leader of a new process group. It gets no other open file than its three streams, no blocked
    /// signal, and <c>SIGPIPE</c>'s usual effect, which .NET turns off in this process.
    /// </summary>
    /// <param name="path">The program's path; <c>PATH</c> is not searched.</param>
    /// <param name="arguments">Its arguments, from the program's name on.</param>
    /// <param name="environment">All its variables, each as <c>name=value</c>.</param>
    /// <param name="streams">What becomes its standard input, output and error; <see langword="null"/> passes on this process's own.</param>
    /// <returns>The process ID, which is the group's ID too.</returns>
    /// <exception cref="Win32Exception">The program did not start.</exception>
    public static int Start(string path, IReadOnlyList<string> arguments, IReadOnlyList<string> environment, IReadOnlyList<SafeHandle?> streams)
    {
        nint attributes = Marshal.AllocHGlobal(NativeStructureSize);
        try
        {
            ThrowIfFailed(InitializeAttributes(attributes));
            try
            {
                SetAttributes(attributes);
                return Start(path, arguments, environment, streams, attributes);
            }
            finally
            {
                _ = DestroyAttributes(attributes);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(attributes);
        }
    }

    private static int Start(string path, IReadOnlyList<string> arguments, IReadOnlyList<string> environment, IReadOnlyList<SafeHandle?> streams, nint attributes)
    {
        nint fileActions = Marshal.AllocHGlobal(NativeStructureSize);
        try
        {
            ThrowIfFailed(InitializeFileActions(fileActions));
            try
            {
                for (int stream = 0; stream < streams.Count; stream++)
                {
                    if (streams[stream] is SafeHandle handle)
                    {
                        ThrowIfFailed(AddDuplicate(fileActions, (int)handle.DangerousGetHandle(), stream));
                    }
                }

                return Start(path, arguments, environment, attributes, fileActions);
            }
            finally
            {
                _ = DestroyFileActions(fileActions);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(fileActions);
        }
    }

    private static int Start(string path, IReadOnlyList<string> arguments, IReadOnlyList<string> environment, nint attributes, nint fileActions)
    {
        nint[] argumentTexts = AllocateTexts(arguments);
        nint[] environmentTexts = AllocateTexts(environment);
        try
        {
            ThrowIfFailed(Spawn(out int processId, path, fileActions, attributes, argumentTexts, environmentTexts));
            return processId;
        }
        finally
        {
            Array.ForEach(argumentTexts, Marshal.FreeCoTaskMem);
            Array.ForEach(environmentTexts, Marshal.FreeCoTaskMem);
        }
    }

    private static void SetAttributes(nint attributes)
    {
        byte[] signals = new byte[NativeStructureSize];
        ThrowIfFailed(EmptySignals(signals));
        ThrowIfFailed(SetMask(attributes, signals));
        ThrowIfFailed(AddSignal(signals, BrokenPipeSignal));
        ThrowIfFailed(SetDefaults(attributes, signals));

        // Group 0 is a new one with the child's own ID.
        ThrowIfFailed(SetGroup(attributes, 0));
        ThrowIfFailed(SetFlags(attributes, SetProcessGroup | SetDefaultSignals | SetSignalMask));
    }

    // The texts and the null that ends the list.
    private static nint[] AllocateTexts(IReadOnlyList<string> texts) => [.. texts.Select(Marshal.StringToCoTaskMemUTF8), 0];

    private static void ThrowIfFailed(int error)
    {
        if (error != 0)
        {
            throw new Win32Exception(error);
        }
    }

    [DllImport("libc", EntryPoint = "posix_spawn")]
    private static extern int Spawn(out int processId, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, nint fileActions, nint attributes, nint[] arguments, nint[] environment);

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

    [DllImport("libc", EntryPoint = "sigemptyset")]
    private static extern int EmptySignals(byte[] signals);

    [DllImport("libc", EntryPoint = "sigaddset")]
    private static extern int AddSignal(byte[] signals, int signal);
}
