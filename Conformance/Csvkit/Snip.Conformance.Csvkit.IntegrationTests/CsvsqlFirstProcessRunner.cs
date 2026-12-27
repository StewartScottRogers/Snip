namespace Snip.Conformance.Csvkit;

/// <summary>
/// Runs, before each program the harness starts, that program's own <c>csvsql</c> in the same directory: csvkit's
/// before the upstream tool and <c>snip csv csvsql</c> before <c>snip</c>. So each reads what it wrote itself.
/// </summary>
/// <param name="csvsqlPath">csvkit's <c>csvsql</c>.</param>
/// <param name="snipPath">The <c>snip</c> executable.</param>
/// <param name="csvsqlArguments">The arguments of the earlier run, which must exit 0.</param>
internal sealed class CsvsqlFirstProcessRunner(string csvsqlPath, string snipPath, IReadOnlyList<string> csvsqlArguments) : IProcessRunner
{
    private readonly ChildProcessRunner runner = new();

    public async Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
    {
        ProcessCommand first = command.ExecutablePath == snipPath
            ? command with { Arguments = ["csv", "csvsql", .. csvsqlArguments] }
            : command with { ExecutablePath = csvsqlPath, Arguments = csvsqlArguments };
        ProcessResult written = await runner.RunAsync(first, cancellation);
        Assert.AreEqual(0, written.ExitCode, $"{first.ExecutablePath} did not write the database.");
        return await runner.RunAsync(command, cancellation);
    }
}
