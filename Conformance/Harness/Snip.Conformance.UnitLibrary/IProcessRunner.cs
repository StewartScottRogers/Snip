namespace Snip.Conformance;

/// <summary>Runs a program to its end: the seam between the harness and the operating system.</summary>
public interface IProcessRunner
{
    /// <summary>Runs a program and collects what it produced.</summary>
    /// <param name="command">The program to run.</param>
    /// <param name="cancellation">Stops the program.</param>
    /// <returns>The exit code and the bytes of both output streams.</returns>
    Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation);
}
