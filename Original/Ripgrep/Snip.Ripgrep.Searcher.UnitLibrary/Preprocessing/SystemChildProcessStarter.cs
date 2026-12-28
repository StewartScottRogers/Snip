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

        SpawnedProgram program;
        try
        {
            program = files.IsWindows ? StartOnWindows(command) : StartElsewhere(command);
        }
        catch (Win32Exception exception)
        {
            throw RipgrepProcessStart.SystemError(exception.NativeErrorCode);
        }

        return new SystemChildProcess(program, command.StandardInputPath);
    }

    private SpawnedProgram StartElsewhere(ChildProcessCommand command)
    {
        PreparedStart start = new(RipgrepProcessStart.ForUnix(command, files), null);
        SideEffectGate.ThrowIfProgramRefused(command.Program);
        return SpawnedProgram.Start(start.Redirecting(command.StandardInputPath is not null, output: true, error: true));
    }

    private SpawnedProgram StartOnWindows(ChildProcessCommand command)
    {
        ProcessStartInfo startInfo = RipgrepProcessStart.ForWindows(command, files);
        startInfo.UseShellExecute = false;
        startInfo.RedirectStandardInput = command.StandardInputPath is not null;
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;
        SideEffectGate.ThrowIfProgramRefused(command.Program);
        Process process = new() { StartInfo = startInfo };
        try
        {
            process.Start();
        }
        catch
        {
            process.Dispose();
            throw;
        }

        Stream? input = startInfo.RedirectStandardInput ? process.StandardInput.BaseStream : null;
        return new SpawnedProgram(RunningProgram.Of(process), input, process.StandardOutput.BaseStream, process.StandardError.BaseStream);
    }

    [ExcludeFromCodeCoverage(Justification = "Needs a real child process; only an Integration test may start one (ADR-0008).")]
    private sealed class SystemChildProcess : IChildProcess
    {
        private readonly SpawnedProgram program;
        private readonly Task<byte[]> standardError;
        private readonly Task standardInput;

        public SystemChildProcess(SpawnedProgram program, string? standardInputPath)
        {
            this.program = program;
            standardError = ReadAllAsync(program.Error!);
            standardInput = standardInputPath is null ? Task.CompletedTask : CopyFileToStandardInputAsync(standardInputPath);
        }

        public Stream StandardOutput => program.Output!;

        public int CloseOutputAndWaitForExit()
        {
            program.Output!.Dispose();
            program.Running.WaitForExit();
            return program.Running.ExitCode;
        }

        public byte[] ReadStandardError() => standardError.GetAwaiter().GetResult();

        public void Dispose() => program.Dispose();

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
            Stream input = program.Input!;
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
