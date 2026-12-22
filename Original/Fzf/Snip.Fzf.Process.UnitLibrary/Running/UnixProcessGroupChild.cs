using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// A child off Windows that leads a process group of its own, as fzf's <c>Setpgid</c> makes it. Killing it kills the group, so a
/// process it left in the background goes too when the child itself has exited. <see cref="System.Diagnostics.Process"/> cannot
/// make a group, so this starts the child with libc's <c>posix_spawnp</c>.
/// </summary>
/// <remarks>
/// The group has the child's process ID. The system gives that ID to nobody else while the child has not been reaped, so the child
/// is reaped only once nothing can kill the group any more: a kill never reaches a process the finder did not start.
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "A real child process, which a unit test cannot start; Snip.Fzf.Process.IntegrationTests run it.")]
[UnsupportedOSPlatform("windows")]
internal sealed class UnixProcessGroupChild : IStartedChild
{
    private const int KillSignal = 9;
    private const int BrokenPipeSignal = 13;
    private const int InterruptedSystemCall = 4;
    private const short SetProcessGroupAndDefaultSignals = 0x02 | 0x04;
    private const int OneProcess = 1;
    private const int Exited = 4;

    // Larger than posix_spawnattr_t, posix_spawn_file_actions_t, sigset_t and siginfo_t are on Linux and macOS.
    private const int StructureSize = 1024;

    private readonly Lock gate = new();
    private readonly int processId;
    private readonly AnonymousPipeServerStream? input;
    private readonly AnonymousPipeServerStream? output;
    private readonly AnonymousPipeServerStream? error;
    private readonly Task exit;
    private int? exitCode;

    private UnixProcessGroupChild(int processId, AnonymousPipeServerStream? input, AnonymousPipeServerStream? output, AnonymousPipeServerStream? error)
    {
        this.processId = processId;
        this.input = input;
        this.output = output;
        this.error = error;
        exit = Task.Factory.StartNew(WaitWithoutReaping, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    /// <inheritdoc/>
    public Stream StandardInput => input!;

    /// <inheritdoc/>
    public Stream StandardOutput => output!;

    /// <inheritdoc/>
    public Stream StandardError => error!;

    // Linux and macOS number WNOWAIT differently.
    private static int ExitedButNotReaped => Exited | (OperatingSystem.IsLinux() ? 0x01000000 : 0x20);

    /// <summary>Starts the child.</summary>
    /// <param name="startInfo">The program, its argument list, its environment and which streams are pipes.</param>
    /// <returns>The child.</returns>
    /// <exception cref="Win32Exception">The program cannot be started.</exception>
    public static UnixProcessGroupChild Start(ProcessStartInfo startInfo)
    {
        AnonymousPipeServerStream? input = startInfo.RedirectStandardInput ? new(PipeDirection.Out) : null;
        AnonymousPipeServerStream? output = startInfo.RedirectStandardOutput ? new(PipeDirection.In) : null;
        AnonymousPipeServerStream? error = startInfo.RedirectStandardError ? new(PipeDirection.In) : null;
        AnonymousPipeServerStream?[] pipes = [input, output, error];
        try
        {
            int processId = Spawn(startInfo, pipes);
            foreach (AnonymousPipeServerStream? pipe in pipes)
            {
                pipe?.DisposeLocalCopyOfClientHandle();
            }

            return new UnixProcessGroupChild(processId, input, output, error);
        }
        catch
        {
            foreach (AnonymousPipeServerStream? pipe in pipes)
            {
                pipe?.Dispose();
            }

            throw;
        }
    }

    /// <inheritdoc/>
    public Task WaitForExitAsync(CancellationToken cancellationToken) => exit.WaitAsync(cancellationToken);

    /// <inheritdoc/>
    public int ReadExitCode()
    {
        lock (gate)
        {
            return exitCode ??= Reap();
        }
    }

    /// <inheritdoc/>
    public void Kill()
    {
        lock (gate)
        {
            if (exitCode is null)
            {
                _ = SendSignal(-processId, KillSignal);
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        input?.Dispose();
        output?.Dispose();
        error?.Dispose();
        _ = exit.ContinueWith(_ => ReadExitCode(), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
    }

    private static int Spawn(ProcessStartInfo startInfo, AnonymousPipeServerStream?[] pipes)
    {
        nint attributes = Marshal.AllocHGlobal(StructureSize);
        nint fileActions = Marshal.AllocHGlobal(StructureSize);
        nint defaultSignals = Marshal.AllocHGlobal(StructureSize);
        nint[] arguments = ToNativeStrings([startInfo.FileName, .. startInfo.ArgumentList]);
        nint[] environment = ToNativeStrings(startInfo.Environment.Where(variable => variable.Value is not null).Select(variable => variable.Key + "=" + variable.Value));
        try
        {
            ThrowIfFailed(InitializeAttributes(attributes));
            ThrowIfFailed(InitializeFileActions(fileActions));

            // .NET ignores SIGPIPE, and a child would inherit that.
            _ = EmptySignals(defaultSignals);
            _ = AddSignal(defaultSignals, BrokenPipeSignal);
            ThrowIfFailed(SetDefaultSignals(attributes, defaultSignals));
            ThrowIfFailed(SetProcessGroup(attributes, 0));
            ThrowIfFailed(SetFlags(attributes, SetProcessGroupAndDefaultSignals));
            for (int stream = 0; stream < pipes.Length; stream++)
            {
                if (pipes[stream] is AnonymousPipeServerStream pipe)
                {
                    ThrowIfFailed(AddDuplicate(fileActions, (int)pipe.ClientSafePipeHandle.DangerousGetHandle(), stream));
                }
            }

            ThrowIfFailed(SpawnFromPath(out int processId, startInfo.FileName, fileActions, attributes, arguments, environment));
            _ = DestroyFileActions(fileActions);
            _ = DestroyAttributes(attributes);
            return processId;
        }
        finally
        {
            Array.ForEach(arguments, Marshal.FreeCoTaskMem);
            Array.ForEach(environment, Marshal.FreeCoTaskMem);
            Marshal.FreeHGlobal(defaultSignals);
            Marshal.FreeHGlobal(fileActions);
            Marshal.FreeHGlobal(attributes);
        }
    }

    // Ends with the null pointer that ends argv and envp.
    private static nint[] ToNativeStrings(IEnumerable<string> texts) => [.. texts.Select(Marshal.StringToCoTaskMemUTF8), 0];

    private static void ThrowIfFailed(int error)
    {
        if (error != 0)
        {
            throw new Win32Exception(error, Marshal.GetPInvokeErrorMessage(error));
        }
    }

    private void WaitWithoutReaping()
    {
        nint information = Marshal.AllocHGlobal(StructureSize);
        try
        {
            while (WaitForState(OneProcess, processId, information, ExitedButNotReaped) != 0 && Marshal.GetLastPInvokeError() == InterruptedSystemCall)
            {
                // A signal came first.
            }
        }
        finally
        {
            Marshal.FreeHGlobal(information);
        }
    }

    private int Reap()
    {
        int status;
        while (WaitForProcess(processId, out status, 0) < 0)
        {
            if (Marshal.GetLastPInvokeError() != InterruptedSystemCall)
            {
                // Something else in the process reaped it, so its exit code is lost.
                return -1;
            }
        }

        return UnixWaitStatus.ExitCode(status);
    }

    [DllImport("libc", EntryPoint = "posix_spawnp")]
    private static extern int SpawnFromPath(out int processId, [MarshalAs(UnmanagedType.LPUTF8Str)] string file, nint fileActions, nint attributes, nint[] arguments, nint[] environment);

    [DllImport("libc", EntryPoint = "posix_spawnattr_init")]
    private static extern int InitializeAttributes(nint attributes);

    [DllImport("libc", EntryPoint = "posix_spawnattr_destroy")]
    private static extern int DestroyAttributes(nint attributes);

    [DllImport("libc", EntryPoint = "posix_spawnattr_setflags")]
    private static extern int SetFlags(nint attributes, short flags);

    [DllImport("libc", EntryPoint = "posix_spawnattr_setpgroup")]
    private static extern int SetProcessGroup(nint attributes, int processGroup);

    [DllImport("libc", EntryPoint = "posix_spawnattr_setsigdefault")]
    private static extern int SetDefaultSignals(nint attributes, nint signals);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_init")]
    private static extern int InitializeFileActions(nint fileActions);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_destroy")]
    private static extern int DestroyFileActions(nint fileActions);

    [DllImport("libc", EntryPoint = "posix_spawn_file_actions_adddup2")]
    private static extern int AddDuplicate(nint fileActions, int descriptor, int newDescriptor);

    [DllImport("libc", EntryPoint = "sigemptyset")]
    private static extern int EmptySignals(nint signals);

    [DllImport("libc", EntryPoint = "sigaddset")]
    private static extern int AddSignal(nint signals, int signal);

    [DllImport("libc", EntryPoint = "kill")]
    private static extern int SendSignal(int processOrGroup, int signal);

    [DllImport("libc", EntryPoint = "waitid", SetLastError = true)]
    private static extern int WaitForState(int idType, int id, nint information, int options);

    [DllImport("libc", EntryPoint = "waitpid", SetLastError = true)]
    private static extern int WaitForProcess(int processId, out int status, int options);
}
