using System.Diagnostics;

namespace Snip.Conformance.Miller;

/// <summary>
/// Runs a program with its arguments joined by spaces and nothing quoted, so that a test writes the command line exactly as <c>cmd.exe</c> passes it on.
/// </summary>
internal sealed class RawCommandLineRunner : IProcessRunner
{
    /// <inheritdoc />
    public async Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
    {
        ProcessStartInfo startInfo = new(command.ExecutablePath, string.Join(' ', command.Arguments))
        {
            WorkingDirectory = command.WorkingDirectory,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach ((string name, string? value) in command.Environment)
        {
            startInfo.Environment.Remove(name);
            if (value is not null)
            {
                startInfo.Environment[name] = value;
            }
        }

        using Process process = Process.Start(startInfo)!;
        process.StandardInput.Close();
        using MemoryStream output = new();
        using MemoryStream error = new();
        await Task.WhenAll(
            process.StandardOutput.BaseStream.CopyToAsync(output, cancellation),
            process.StandardError.BaseStream.CopyToAsync(error, cancellation),
            process.WaitForExitAsync(cancellation));
        return new ProcessResult(process.ExitCode, output.ToArray(), error.ToArray());
    }
}
