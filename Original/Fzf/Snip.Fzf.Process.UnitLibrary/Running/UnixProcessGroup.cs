namespace Snip.Fzf.Process.Running;

/// <summary>
/// The process group a child was started in as its leader, so the group's ID is the child's. The group is only killed while the
/// child is unreaped: until then the system gives its ID to no other process or group, also when the child has exited (ADR-0302).
/// </summary>
/// <param name="leader">The child's process ID.</param>
/// <param name="calls">The system calls.</param>
internal sealed class UnixProcessGroup(int leader, IUnixProcessCalls calls)
{
    private const int InitProcess = 1;

    private readonly Lock gate = new();
    private bool isReaped;
    private int? exitCode;

    /// <summary>
    /// Kills every process in the group, as fzf's <c>KillCommand</c> does. Does nothing once the child is reaped, by
    /// <see cref="Reap"/> or by anything else, and never signals this process's own group or the IDs that <c>kill</c> reads as
    /// "my group", "every process" or <c>init</c>.
    /// </summary>
    public void Kill()
    {
        lock (gate)
        {
            if (!isReaped && leader > InitProcess && leader != calls.OwnProcessGroup() && calls.IsChild(leader))
            {
                calls.KillGroup(leader);
            }
        }
    }

    /// <summary>Reaps the exited child, once; from then on <see cref="Kill"/> does nothing.</summary>
    /// <returns>Its exit code, or <see langword="null"/> when something else reaped it.</returns>
    public int? Reap()
    {
        lock (gate)
        {
            if (!isReaped)
            {
                exitCode = calls.Reap(leader);
                isReaped = true;
            }

            return exitCode;
        }
    }
}
