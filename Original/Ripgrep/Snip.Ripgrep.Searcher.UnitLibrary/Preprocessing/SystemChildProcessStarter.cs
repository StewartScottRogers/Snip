using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Snip.SideEffects;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>Starts each command as a real child process, its standard output and standard error captured, and a file copied to its standard input when the command names one.</summary>
// Excluded from coverage (ADR-0008): every line needs a real child process, which only an Integration test may start.
[ExcludeFromCodeCoverage(Justification = "Needs a real child process; only an Integration test may start one (ADR-0008).")]
public sealed class SystemChildProcessStarter : IChildProcessStarter
{
    /// <inheritdoc />
    public IChildProcess Start(ChildProcessCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        SideEffectGate.ThrowIfProgramRefused(command.Program);
        ProcessStartInfo startInfo = new(command.Program, command.Arguments)
        {
            UseShellExecute = false,
            RedirectStandardInput = command.StandardInputPath is not null,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        Process process = new() { StartInfo = startInfo };
        try
        {
            process.Start();
        }
        catch (Win32Exception exception)
        {
            process.Dispose();
            throw new ChildProcessStartException($"{new Win32Exception(exception.NativeErrorCode).Message} (os error {exception.NativeErrorCode})");
        }

        return new SystemChildProcess(process, command.StandardInputPath);
    }

    [ExcludeFromCodeCoverage(Justification = "Needs a real child process; only an Integration test may start one (ADR-0008).")]
    private sealed class SystemChildProcess : IChildProcess
    {
        private readonly Process process;
        private readonly Task<byte[]> standardError;
        private readonly Task standardInput;

        public SystemChildProcess(Process process, string? standardInputPath)
        {
            this.process = process;
            standardError = ReadAllAsync(process.StandardError.BaseStream);
            standardInput = standardInputPath is null ? Task.CompletedTask : CopyFileToStandardInputAsync(standardInputPath);
        }

        public Stream StandardOutput => process.StandardOutput.BaseStream;

        public int CloseOutputAndWaitForExit()
        {
            process.StandardOutput.BaseStream.Dispose();
            process.WaitForExit();
            return process.ExitCode;
        }

        public byte[] ReadStandardError() => standardError.GetAwaiter().GetResult();

        public void Dispose() => process.Dispose();

        private static async Task<byte[]> ReadAllAsync(Stream stream)
        {
            using MemoryStream buffer = new();
            await stream.CopyToAsync(buffer).ConfigureAwait(false);
            return buffer.ToArray();
        }

        private async Task CopyFileToStandardInputAsync(string path)
        {
            Stream input = process.StandardInput.BaseStream;
            try
            {
                await using FileStream file = File.OpenRead(path);
                await file.CopyToAsync(input).ConfigureAwait(false);
            }
            catch (IOException)
            {
                // The process may stop reading before the end of the file, as a preprocessor that reads only its argument does.
            }
            finally
            {
                try
                {
                    input.Dispose();
                }
                catch (IOException)
                {
                    // Closing a pipe the process has already closed.
                }
            }
        }
    }
}
