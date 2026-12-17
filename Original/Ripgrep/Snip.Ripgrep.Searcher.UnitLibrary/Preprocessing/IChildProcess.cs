namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>A running child process whose output ripgrep searches.</summary>
public interface IChildProcess : IDisposable
{
    /// <summary>The process's standard output.</summary>
    Stream StandardOutput { get; }

    /// <summary>Closes <see cref="StandardOutput"/>, so a process still writing ends, and waits for the process to exit.</summary>
    /// <returns>The exit code.</returns>
    int CloseOutputAndWaitForExit();

    /// <summary>Everything the process wrote to its standard error; call it after the process has exited.</summary>
    /// <returns>The bytes.</returns>
    byte[] ReadStandardError();
}
