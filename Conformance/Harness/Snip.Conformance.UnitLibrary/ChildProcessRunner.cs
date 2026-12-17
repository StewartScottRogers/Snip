using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Snip.Conformance;

/// <summary>Runs a program as a real child process; cancelling kills it and every process it started.</summary>
// Excluded from coverage (ADR-0008): every line needs a real child process, which only an Integration test
// may start. Snip.Conformance.IntegrationTests covers it; all logic that needs no process lives elsewhere.
[ExcludeFromCodeCoverage(Justification = "Needs a real child process; covered by Snip.Conformance.IntegrationTests (ADR-0008).")]
public sealed class ChildProcessRunner : IProcessRunner
{
    /// <inheritdoc />
    public async Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(command);
        cancellation.ThrowIfCancellationRequested();
        using Process process = new() { StartInfo = command.ToStartInfo() };
        process.Start();
        try
        {
            using MemoryStream output = new();
            using MemoryStream error = new();
            await Task.WhenAll(
                WriteInputAsync(process, command.StandardInput, cancellation),
                process.StandardOutput.BaseStream.CopyToAsync(output, cancellation),
                process.StandardError.BaseStream.CopyToAsync(error, cancellation),
                process.WaitForExitAsync(cancellation)).ConfigureAwait(false);
            return new ProcessResult(process.ExitCode, output.ToArray(), error.ToArray());
        }
        catch
        {
            process.Kill(entireProcessTree: true);
            throw;
        }
    }

    // A program may exit without reading its input; the broken pipe that gives is not a failure of the run.
    private static async Task WriteInputAsync(Process process, ReadOnlyMemory<byte> input, CancellationToken cancellation)
    {
        try
        {
            await using Stream stream = process.StandardInput.BaseStream;
            await stream.WriteAsync(input, cancellation).ConfigureAwait(false);
        }
        catch (IOException)
        {
        }
    }
}
