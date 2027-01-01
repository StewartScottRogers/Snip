using System.Diagnostics.CodeAnalysis;
using Snip.ProgramStart;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// A child on Linux or macOS in this process's own group. Killing it kills it and the descendants found through their parents, so one
/// whose parent has exited goes on running.
/// </summary>
/// <param name="program">The started program.</param>
[ExcludeFromCodeCoverage(Justification = "Holds a real child process; Snip.Fzf.Process.IntegrationTests run it.")]
internal sealed class SpawnedTreeChild(SpawnedProgram program) : FzfStartedChild
{
    /// <inheritdoc/>
    public override Stream? StandardInput => program.Input;

    /// <inheritdoc/>
    public override Stream? StandardOutput => program.Output;

    /// <inheritdoc/>
    public override Stream? StandardError => program.Error;

    /// <inheritdoc/>
    public override void Kill() => program.Running.KillTree();

    /// <inheritdoc/>
    public override async Task<int> WaitForExitAsync(CancellationToken cancellationToken)
    {
        await program.Running.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return program.Running.ExitCode;
    }

    /// <inheritdoc/>
    public override void Dispose() => program.Dispose();
}
