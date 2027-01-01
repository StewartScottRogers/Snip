namespace Snip.Conformance.Diff;

// Adds to the tree a program is about to run in what a fixture cannot hold, such as symbolic links. Each program gets a fresh tree.
internal sealed class PreparingRunner(IProcessRunner runner, Action<string>? prepare) : IProcessRunner
{
    public Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
    {
        prepare?.Invoke(command.WorkingDirectory);
        return runner.RunAsync(command, cancellation);
    }
}
