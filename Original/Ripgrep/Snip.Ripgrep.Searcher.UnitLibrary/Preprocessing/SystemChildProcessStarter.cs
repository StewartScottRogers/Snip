using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Snip.ProgramStart;
using Snip.SideEffects;
using Snip.UnixPaths;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>Starts each command as a real child process, its standard output and standard error captured, and a file copied to its standard input when the command names one.</summary>
// Excluded from coverage (ADR-0008): every line needs a real child process, which only an Integration test may start.
[ExcludeFromCodeCoverage(Justification = "Needs a real child process; only an Integration test may start one (ADR-0008).")]
public sealed class SystemChildProcessStarter(ProgramFileSystem files) : IChildProcessStarter
{
    /// <summary>Creates one that looks for programs as .NET sees this process's disk.</summary>
    public SystemChildProcessStarter()
        : this(ProgramFileSystem.OfThisProcess)
    {
    }

    /// <inheritdoc />
    public IChildProcess Start(ChildProcessCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        SideEffectGate.ThrowIfProgramRefused(command.Program);
        if (ChildExitSignal.FindWaitRefusal(command.Program) is string refusal)
        {
            throw new ChildProcessStartException(refusal) { IsAlwaysAnError = true };
        }

        ProcessStartInfo startInfo = RipgrepProcessStart.For(command, files);
        startInfo.UseShellExecute = false;
        startInfo.RedirectStandardInput = command.StandardInputPath is not null;
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;
        Process process = new() { StartInfo = startInfo };
        try
        {
            process.Start();
        }
        catch (Win32Exception exception)
        {
            process.Dispose();
            throw RipgrepProcessStart.SystemError(exception.NativeErrorCode);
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

        // A relative path starts at the working directory, whose own name may be any bytes; .NET would read it as another.
        private static FileStream OpenToRead(string path)
        {
            string fullPath = PathFiles.FullPath(path);
            return !OperatingSystem.IsWindows() && PathBytes.HasByteOutsideUtf8(fullPath) ? UnixFiles.OpenFile(fullPath) : File.OpenRead(path);
        }

        private async Task CopyFileToStandardInputAsync(string path)
        {
            Stream input = process.StandardInput.BaseStream;
            try
            {
                await using FileStream file = OpenToRead(path);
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
