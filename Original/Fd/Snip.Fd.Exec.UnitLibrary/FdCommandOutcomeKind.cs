namespace Snip.Fd.Exec;

/// <summary>How an attempt to run a command ended.</summary>
public enum FdCommandOutcomeKind
{
    /// <summary>The command ran and exited with a code.</summary>
    Exited,

    /// <summary>The program could not be found.</summary>
    ProgramNotFound,

    /// <summary>The program was found but could not be started.</summary>
    LaunchFailed,
}
