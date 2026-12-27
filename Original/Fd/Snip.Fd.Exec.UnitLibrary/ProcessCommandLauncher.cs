using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Snip.ProgramStart;
using Snip.SideEffects;

namespace Snip.Fd.Exec;

/// <summary>
/// Starts each command as a real child process, waits for it and reports its exit code (ADR-0025).
/// As under fd (ADR-0506), a command reads snip's own standard input and its output and error go to the streams given, passed through
/// as they arrive; where no stream is given the command has this process's own, which is how it gets a terminal. When each command
/// is written whole (fd's parallel <c>-x</c>), its standard input is empty and its output and error are
/// held until it ends and then written together, so no two commands' output interleave. A program
/// that cannot be found, by the rules of <see cref="FdProgramSearch"/>, reports <see cref="FdCommandOutcome.ProgramNotFound"/>; any other start failure
/// reports <see cref="FdCommandOutcome.LaunchFailed"/> with the operating system's message. Cancelling
/// kills the command and every process it started.
/// </summary>
// Excluded from coverage (ADR-0008): every line needs a real child process, which only an Integration test
// may start. Snip.Fd.Exec.IntegrationTests covers it; all logic that needs no process lives elsewhere.
[ExcludeFromCodeCoverage(Justification = "Needs a real child process; covered by Snip.Fd.Exec.IntegrationTests (ADR-0008).")]
public sealed class ProcessCommandLauncher : IFdCommandLauncher
{
    // The operating system's "no such file" error, which .NET reports on Windows, Linux and macOS alike.
    private const int FileNotFoundError = 2;

    private readonly Stream? standardOutput;
    private readonly Stream? standardError;
    private readonly bool writeEachCommandWhole;
    private readonly Lock writeGate = new();
    private readonly ProgramFileSystem files;
    private readonly string? workingDirectory;

    /// <summary>Creates a launcher.</summary>
    /// <param name="standardOutput">Where each command's standard output goes; <see langword="null"/> to give it this process's own.</param>
    /// <param name="standardError">Where each command's standard error goes; <see langword="null"/> to give it this process's own.</param>
    /// <param name="writeEachCommandWhole">
    /// Whether to hold each command's output until it ends and write it whole, standard output first.
    /// </param>
    public ProcessCommandLauncher(Stream? standardOutput, Stream? standardError, bool writeEachCommandWhole)
        : this(standardOutput, standardError, writeEachCommandWhole, ProgramFileSystem.OfThisProcess)
    {
    }

    /// <summary>Creates a launcher that looks for each program on the system given.</summary>
    /// <param name="standardOutput">Where each command's standard output goes; <see langword="null"/> to give it this process's own.</param>
    /// <param name="standardError">Where each command's standard error goes; <see langword="null"/> to give it this process's own.</param>
    /// <param name="writeEachCommandWhole">
    /// Whether to hold each command's output until it ends and write it whole, standard output first.
    /// </param>
    /// <param name="files">The system to search, which answers for paths that are not UTF-8 by their bytes.</param>
    public ProcessCommandLauncher(Stream? standardOutput, Stream? standardError, bool writeEachCommandWhole, ProgramFileSystem files)
        : this(standardOutput, standardError, writeEachCommandWhole, files, null)
    {
    }

    /// <summary>Creates a launcher that starts each command in a directory of its own, as fd's <c>--base-directory</c> has it.</summary>
    /// <param name="standardOutput">Where each command's standard output goes; <see langword="null"/> to give it this process's own.</param>
    /// <param name="standardError">Where each command's standard error goes; <see langword="null"/> to give it this process's own.</param>
    /// <param name="writeEachCommandWhole">
    /// Whether to hold each command's output until it ends and write it whole, standard output first.
    /// </param>
    /// <param name="files">The system to search, which answers for paths that are not UTF-8 by their bytes.</param>
    /// <param name="workingDirectory">
    /// The full path each command starts in, which a program given by a relative path is found from; <see langword="null"/> for the process's own.
    /// </param>
    public ProcessCommandLauncher(Stream? standardOutput, Stream? standardError, bool writeEachCommandWhole, ProgramFileSystem files, string? workingDirectory)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (writeEachCommandWhole)
        {
            // Output held until the command ends needs somewhere to be written.
            ArgumentNullException.ThrowIfNull(standardOutput);
            ArgumentNullException.ThrowIfNull(standardError);
        }

        this.standardOutput = standardOutput;
        this.standardError = standardError;
        this.writeEachCommandWhole = writeEachCommandWhole;
        this.files = files;
        this.workingDirectory = workingDirectory;
    }

    /// <inheritdoc />
    public async Task<FdCommandOutcome> LaunchAsync(IReadOnlyList<string> commandLine, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(commandLine);
        cancellationToken.ThrowIfCancellationRequested();
        SideEffectGate.ThrowIfProgramRefused(commandLine[0]);
        (ProcessStartInfo? start, FdCommandOutcome? failure) = FdProcessStart.For(commandLine, files, workingDirectory);
        if (start is null)
        {
            return failure!;
        }

        if (ChildExitSignal.FindWaitRefusal(commandLine[0]) is string refusal)
        {
            return FdCommandOutcome.LaunchFailed(refusal);
        }

        start.RedirectStandardInput = writeEachCommandWhole;
        start.RedirectStandardOutput = standardOutput is not null;
        start.RedirectStandardError = standardError is not null;
        using Process process = new() { StartInfo = start };
        try
        {
            process.Start();
        }
        catch (Win32Exception exception)
        {
            return exception.NativeErrorCode == FileNotFoundError
                ? FdCommandOutcome.ProgramNotFound()
                : FdProgramSearch.LaunchFailed(exception.NativeErrorCode);
        }

        try
        {
            if (writeEachCommandWhole)
            {
                process.StandardInput.Close();
            }

            await CopyOutputAndWaitAsync(process, cancellationToken).ConfigureAwait(false);
            return FdCommandOutcome.Exited(process.ExitCode);
        }
        catch
        {
            process.Kill(entireProcessTree: true);
            throw;
        }
    }

    private async Task CopyOutputAndWaitAsync(Process process, CancellationToken cancellationToken)
    {
        if (!writeEachCommandWhole)
        {
            await Task.WhenAll(
                standardOutput is null ? Task.CompletedTask : PassThroughAsync(process.StandardOutput.BaseStream, standardOutput, cancellationToken),
                standardError is null ? Task.CompletedTask : PassThroughAsync(process.StandardError.BaseStream, standardError, cancellationToken),
                process.WaitForExitAsync(cancellationToken)).ConfigureAwait(false);
            return;
        }

        using MemoryStream output = new();
        using MemoryStream error = new();
        await Task.WhenAll(
            process.StandardOutput.BaseStream.CopyToAsync(output, cancellationToken),
            process.StandardError.BaseStream.CopyToAsync(error, cancellationToken),
            process.WaitForExitAsync(cancellationToken)).ConfigureAwait(false);
        lock (writeGate)
        {
            WriteAndFlush(standardOutput!, output.GetBuffer().AsSpan(0, (int)output.Length));
            WriteAndFlush(standardError!, error.GetBuffer().AsSpan(0, (int)error.Length));
        }
    }

    // Passes the command's output on as it arrives; one stream is written by one command at a time.
    private async Task PassThroughAsync(Stream source, Stream destination, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[8192];
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            lock (writeGate)
            {
                WriteAndFlush(destination, buffer.AsSpan(0, read));
            }
        }
    }

    // Under the lock, so written synchronously: no two commands' bytes interleave in one stream.
    private static void WriteAndFlush(Stream destination, ReadOnlySpan<byte> bytes)
    {
        destination.Write(bytes);
        destination.Flush();
    }
}
