namespace Snip.Fzf.Process.Running;

/// <summary>The system calls <see cref="UnixProcessGroup"/> makes about a child this process started.</summary>
internal interface IUnixProcessCalls
{
    /// <summary>The group this process is in.</summary>
    /// <returns>The group's ID.</returns>
    int OwnProcessGroup();

    /// <summary>Tells whether a process is still this process's child: running, or exited and not yet reaped.</summary>
    /// <param name="processId">The process.</param>
    /// <returns>Whether it is; its ID can then belong to no other process.</returns>
    bool IsChild(int processId);

    /// <summary>Blocks until a child has exited, and leaves it unreaped.</summary>
    /// <param name="processId">The child.</param>
    void WaitForExit(int processId);

    /// <summary>Takes an exited child's exit code, which frees its ID for other processes.</summary>
    /// <param name="processId">The child.</param>
    /// <returns>The exit code, 128 and the signal's number when a signal ended it; <see langword="null"/> when there is no such exited child.</returns>
    int? Reap(int processId);

    /// <summary>Sends <c>SIGKILL</c> to every process in a group.</summary>
    /// <param name="processGroup">The group.</param>
    void KillGroup(int processGroup);
}
