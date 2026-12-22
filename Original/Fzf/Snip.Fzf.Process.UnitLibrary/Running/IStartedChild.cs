namespace Snip.Fzf.Process.Running;

/// <summary>A child process <see cref="SystemProcessRunner"/> has started.</summary>
internal interface IStartedChild : IDisposable
{
    /// <summary>Writes to the child's standard input. Only for a request that does not pass the finder's own on.</summary>
    Stream StandardInput { get; }

    /// <summary>Reads the child's standard output. Only for a request that does not pass the finder's own on.</summary>
    Stream StandardOutput { get; }

    /// <summary>Reads the child's standard error. Only for a request that does not pass the finder's own on.</summary>
    Stream StandardError { get; }

    /// <summary>Waits until the child itself has exited, whatever it left running.</summary>
    /// <param name="cancellationToken">Ends the wait, not the child.</param>
    Task WaitForExitAsync(CancellationToken cancellationToken);

    /// <summary>The exit code of a child that has exited; 128 and the signal's number when a signal ended it.</summary>
    /// <returns>The exit code.</returns>
    int ReadExitCode();

    /// <summary>Kills the child and the processes it started; does nothing when they have ended.</summary>
    void Kill();
}
