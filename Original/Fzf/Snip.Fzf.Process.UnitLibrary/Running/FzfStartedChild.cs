using System.Diagnostics.CodeAnalysis;

namespace Snip.Fzf.Process.Running;

/// <summary>A child process that <see cref="SystemProcessRunner"/> started, and this process's ends of its redirected streams.</summary>
[ExcludeFromCodeCoverage(Justification = "Holds a real child process.")]
internal abstract class FzfStartedChild : IDisposable
{
    /// <summary>Where the child's standard input is written; <see langword="null"/> when it is not redirected.</summary>
    public abstract Stream? StandardInput { get; }

    /// <summary>Where the child's standard output is read; <see langword="null"/> when it is not redirected.</summary>
    public abstract Stream? StandardOutput { get; }

    /// <summary>Where the child's standard error is read; <see langword="null"/> when it is not redirected.</summary>
    public abstract Stream? StandardError { get; }

    /// <summary>Kills the child and the processes it started that this kind of child can reach. May be called again, and after the child has exited.</summary>
    public abstract void Kill();

    /// <summary>Waits for the child to exit.</summary>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>Its exit code.</returns>
    public abstract Task<int> WaitForExitAsync(CancellationToken cancellationToken);

    /// <summary>Closes this process's ends of the streams and lets go of the child, which goes on if it still runs.</summary>
    public abstract void Dispose();
}
