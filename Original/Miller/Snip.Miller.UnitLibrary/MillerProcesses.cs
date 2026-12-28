using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;
using Snip.Cancellation;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.Records;
using Snip.SideEffects;
using Snip.StandardStreams;

namespace Snip.Miller;

/// <summary>
/// Real child processes, as mlr 6.24.0 starts them: <c>system</c>, <c>| command</c> and <c>--prepipe</c> through the shell
/// (<c>cmd /c</c> on Windows, <c>/bin/sh -c</c> elsewhere), <c>exec</c> directly. A piped command's standard output
/// and standard error are snip's own. Each program gets the run's variables, and is found with them.
/// </summary>
/// <param name="variables">The run's environment variables.</param>
/// <param name="openFile">Opens a file that becomes a command's standard input.</param>
/// <param name="calls">The run's calls. Once the run is cancelled, no command is started and the one that is waited for is stopped with everything it started.</param>
[ExcludeFromCodeCoverage(Justification = "Starts real child processes, which a unit test cannot; the command's tests inject a fake.")]
internal sealed class MillerProcesses(MillerRunEnvironment variables, Func<string, FileStream> openFile, CancellableCalls calls) : IMillerProcesses
{
    /// <summary>How long a command may take to end by itself once the run is cancelled.</summary>
    private static readonly TimeSpan TimeToEndWhenCancelled = TimeSpan.FromMilliseconds(500);

    /// <summary>How long the end of a command that was stopped is waited for. It takes a moment, unless the system is stuck.</summary>
    private static readonly TimeSpan TimeToEndWhenStopped = TimeSpan.FromSeconds(5);

    private readonly MillerProgramSearch search = new(OperatingSystem.IsWindows(), variables.Get, () => Environment.CurrentDirectory, IsProgram);

    /// <summary>The commands that were given a standard input to write to. Closing one of them twice does nothing.</summary>
    private readonly List<(CommandInput Input, CancellationTokenRegistration Stop)> commandInputs = [];

    /// <summary>Why a write to a command that has gone fails, as Go words it.</summary>
    private static string GoneReason => OperatingSystem.IsWindows() ? "The pipe is being closed." : "broken pipe";

    /// <inheritdoc/>
    public string? HostName => Environment.MachineName;

    /// <inheritdoc/>
    public string OperatingSystemName => OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "darwin" : "linux";

    /// <inheritdoc/>
    public string? RunShellCommand(string commandLine)
    {
        SideEffectGate.ThrowIfProgramRefused(commandLine);
        (string shell, string flag) = this.Shell();
        if (this.search.Find(shell) is not string program)
        {
            return null;
        }

        return Run(this.ShellStart(program, flag, commandLine), shell, null, combineOutput: false);
    }

    /// <inheritdoc/>
    public string? RunProgram(MillerProgramRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        SideEffectGate.ThrowIfProgramRefused(request.Program);
        if (this.search.Find(request.Program) is not string program)
        {
            return null;
        }

        ProcessStartInfo start = new(program) { UseShellExecute = false };
        foreach (string argument in request.Arguments)
        {
            start.ArgumentList.Add(argument);
        }

        if (request.Environment is null)
        {
            variables.CopyTo(start.Environment);
        }
        else
        {
            start.Environment.Clear();
            foreach (string pair in request.Environment)
            {
                int equals = pair.IndexOf('=', StringComparison.Ordinal);
                start.Environment[equals < 0 ? pair : pair[..equals]] = equals < 0 ? string.Empty : pair[(equals + 1)..];
            }
        }

        start.WorkingDirectory = request.WorkingDirectory ?? string.Empty;
        return Run(start, request.Program, request.StandardInput, request.CombineOutput);
    }

    /// <inheritdoc/>
    public TextWriter Start(string command)
    {
        SideEffectGate.ThrowIfProgramRefused(command);
        calls.Cancellation.ThrowIfCancellationRequested();
        (string shell, string flag) = this.Shell();
        ThrowIfOnlyAName(shell);
        AnonymousPipeServerStream pipe = new(PipeDirection.Out, HandleInheritability.None);
        SafePipeHandle readEnd = pipe.ClientSafePipeHandle;
        try
        {
            StartedProgram program = this.StartShell(shell, flag, command, new StandardHandles(readEnd, null));
            LinuxPipeWriteStream? knowsWhenItWaits = OperatingSystem.IsLinux() ? new(pipe) : null;
            CommandInput input = new(
                (Stream?)knowsWhenItWaits ?? pipe,
                readEnd,
                GoneReason,
                OwnThreadTimerClock.Instance,
                () => program.WaitForEnd(Timeout.InfiniteTimeSpan),
                () => knowsWhenItWaits?.IsWaiting ?? true);
            this.commandInputs.Add((input, calls.Cancellation.Register(() => Task.Run(() => StopSoon(program), CancellationToken.None))));
            return new StreamWriter(input, MillerTextEncoding.Instance) { AutoFlush = true };
        }
        catch
        {
            readEnd.Dispose();
            pipe.Dispose();
            throw;
        }
    }

    /// <inheritdoc/>
    public void EndCommands()
    {
        foreach ((CommandInput input, CancellationTokenRegistration stop) in this.commandInputs)
        {
            input.Dispose();
            stop.Dispose();
        }

        this.commandInputs.Clear();
    }

    /// <inheritdoc/>
    public bool ShellIsCmd => OperatingSystem.IsWindows() && this.MsysShell() is null;

    /// <inheritdoc/>
    public Stream StartReading(string command, string? inputFile, TextReader standardInput)
    {
        SideEffectGate.ThrowIfProgramRefused(command);
        (string shell, string flag) = this.Shell();
        ThrowIfOnlyAName(shell);
        if (inputFile is null && !IsOwnInput(standardInput))
        {
            AnonymousPipeServerStream copy = new(PipeDirection.Out, HandleInheritability.None);
            StartedCommandOutput output = this.StartShellToRead(shell, flag, command, copy.ClientSafePipeHandle);
            copy.DisposeLocalCopyOfClientHandle();
            CopyInBackground(MillerInputOpener.BytesOf(standardInput), copy);
            return calls.Own(output);
        }

        using SafeHandle? file = inputFile is null ? null : this.OpenForCommand(inputFile);
        return calls.Own(this.StartShellToRead(shell, flag, command, file));
    }

    private StartedCommandOutput StartShellToRead(string shell, string flag, string command, SafeHandle? input)
    {
        AnonymousPipeServerStream output = new(PipeDirection.In, HandleInheritability.None);
        try
        {
            StartedProgram program = this.StartShell(shell, flag, command, new StandardHandles(input, output.ClientSafePipeHandle));
            output.DisposeLocalCopyOfClientHandle();
            return new StartedCommandOutput(output, program.WaitForEnd, program.Stop, calls.Cancellation);
        }
        catch
        {
            output.Dispose();
            throw;
        }
    }

    private StartedProgram StartShell(string shell, string flag, string command, StandardHandles streams)
    {
        calls.Cancellation.ThrowIfCancellationRequested();
        Dictionary<string, string?> environment = [];
        variables.CopyTo(environment);
        try
        {
            return OperatingSystem.IsWindows()
                ? WindowsCommandStart.Start(shell, GoCommandLine.Join(shell, flag, command), environment, streams)
                : UnixCommandStart.Start(shell, [shell, flag, command], environment, streams);
        }
        catch (IOException exception)
        {
            throw new IOException($"fork/exec {shell}: {exception.Message}", exception);
        }
    }

    private SafeFileHandle OpenForCommand(string path)
    {
        if (!Directory.Exists(path))
        {
            return openFile(path).SafeFileHandle;
        }

        return OperatingSystem.IsWindows() ? WindowsCommandStart.OpenDirectory(path) : UnixCommandStart.OpenDirectory(path);
    }

    /// <summary>Tells whether a reader reads this process's own standard input, which a child process can be given as it is.</summary>
    private static bool IsOwnInput(TextReader input) =>
        input is StreamReader reader
            ? reader.BaseStream.GetType() == ProcessStandardStreams.OpenInput().GetType()
            : OperatingSystem.IsWindows() && ReferenceEquals(input, Console.In);

    /// <summary>Copies a command's input to it until either ends, on a thread that does not keep this process running.</summary>
    private static void CopyInBackground(Stream from, Stream to) =>
        new Thread(() =>
        {
            try
            {
                using (to)
                {
                    from.CopyTo(to);
                }
            }
            catch (Exception exception) when (exception is IOException or ObjectDisposedException or OperationCanceledException)
            {
                // The command ended, or closed its input, before the end; or the run was cancelled.
            }
        })
        { IsBackground = true }.Start();

    /// <summary>Refuses a shell that is only a name, such as <c>COMSPEC=cmd.exe</c>, as mlr does. Go looks for it in the current directory alone; snip does not run one from there.</summary>
    private static void ThrowIfOnlyAName(string shell)
    {
        if (OperatingSystem.IsWindows() && shell.AsSpan().IndexOfAny(@":\/") < 0)
        {
            throw new IOException($"fork/exec {shell}: The system cannot find the file specified.");
        }
    }

    private ProcessStartInfo ShellStart(string shell, string flag, string commandLine)
    {
        ProcessStartInfo start = new(shell);
        start.ArgumentList.Add(flag);
        start.ArgumentList.Add(commandLine);
        start.UseShellExecute = false;
        variables.CopyTo(start.Environment);
        return start;
    }

    /// <summary>
    /// The shell mlr 6.24.0 runs commands through (<c>pkg/platform/shellrun_windows.go</c>): <c>/bin/sh -c</c>
    /// outside Windows; on Windows <c>sh -c</c> from the PATH inside MSYS2 (<c>MSYSTEM</c> set), else
    /// <c>%COMSPEC% /c</c>, falling back to <c>C:\Windows\System32\cmd.exe</c>.
    /// </summary>
    private (string Shell, string Flag) Shell()
    {
        if (!OperatingSystem.IsWindows())
        {
            return ("/bin/sh", "-c");
        }

        if (this.MsysShell() is string msysShell)
        {
            return (msysShell, "-c");
        }

        string? comspec = variables.Get("COMSPEC");
        return (string.IsNullOrEmpty(comspec) ? @"C:\Windows\System32\cmd.exe" : comspec, "/c");
    }

    private string? MsysShell() => string.IsNullOrEmpty(variables.Get("MSYSTEM")) ? null : this.search.Find("sh");

    private static bool IsProgram(string path) =>
        File.Exists(path)
        && (OperatingSystem.IsWindows()
            || (File.GetUnixFileMode(path) & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0);

    /// <summary>Stops a program that has not ended by itself shortly after its input was closed.</summary>
    private static void StopSoon(StartedProgram program)
    {
        if (!program.WaitForEnd(TimeToEndWhenCancelled))
        {
            StopQuietly(program.Stop);
        }
    }

    /// <summary>Runs a program to its end as Go's <c>exec.Command</c> does: with no input unless some is given, and without its error output unless that is asked for.</summary>
    /// <param name="start">The program, its arguments, its variables and its directory.</param>
    /// <param name="name">What the program sees as its own name.</param>
    /// <param name="standardInput">Its standard input, which it need not read.</param>
    /// <param name="combineOutput">Whether what it writes to standard error is part of the output.</param>
    /// <returns>The output, or <see langword="null"/> when it did not start or its exit code is not 0.</returns>
    private string? Run(ProcessStartInfo start, string name, string? standardInput, bool combineOutput)
    {
        calls.Cancellation.ThrowIfCancellationRequested();
        try
        {
            return OperatingSystem.IsWindows() ? this.RunOnWindows(start, name, standardInput, combineOutput) : this.RunOnUnix(start, name, standardInput, combineOutput);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException)
        {
            return null;
        }
    }

    private string? RunOnUnix(ProcessStartInfo start, string name, string? standardInput, bool combineOutput)
    {
        try
        {
            return this.RunSpawned(start, name, standardInput, combineOutput);
        }
        catch (EntryPointNotFoundException)
        {
            return this.RunProcess(start, standardInput, combineOutput); // An old C library, and exec's dir option.
        }
    }

    private string? RunSpawned(ProcessStartInfo start, string name, string? standardInput, bool combineOutput)
    {
        using SafeFileHandle nothing = File.OpenHandle("/dev/null", FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
        using AnonymousPipeServerStream output = new(PipeDirection.In, HandleInheritability.None);
        AnonymousPipeServerStream? input = standardInput is null ? null : new(PipeDirection.Out, HandleInheritability.None);
        StartedProgram program;
        try
        {
            SafeHandle written = output.ClientSafePipeHandle;
            StandardHandles streams = new((SafeHandle?)input?.ClientSafePipeHandle ?? nothing, written, combineOutput ? written : nothing);
            program = UnixCommandStart.Start(start.FileName, [name, .. start.ArgumentList], start.Environment, streams, start.WorkingDirectory.Length == 0 ? null : start.WorkingDirectory);
        }
        catch
        {
            input?.Dispose();
            throw;
        }

        output.DisposeLocalCopyOfClientHandle();
        if (input is not null)
        {
            input.DisposeLocalCopyOfClientHandle();
            CopyInBackground(new MemoryStream(MillerTextEncoding.Instance.GetBytes(standardInput!)), input);
        }

        using StreamReader reader = new(output, MillerTextEncoding.Instance, detectEncodingFromByteOrderMarks: false);
        return this.WaitOrStop(
            () =>
            {
                string text = reader.ReadToEnd();
                program.WaitForEnd(Timeout.InfiniteTimeSpan);
                return program.ExitCode() == 0 ? text : null;
            },
            program.Stop,
            program.WaitForEnd);
    }

    /// <summary>
    /// Starts the file found with the command line mlr's Go gives it, so that the program sees <paramref name="name"/> as its own name and
    /// the system searches for nothing (ADR-0569). A NUL, which would cut a text short, starts nothing, as under Go.
    /// </summary>
    [SupportedOSPlatform("windows")]
    private string? RunOnWindows(ProcessStartInfo start, string name, string? standardInput, bool combineOutput)
    {
        string[] words = [name, .. start.ArgumentList];
        if (words.Any(word => word.Contains('\0', StringComparison.Ordinal)))
        {
            return null;
        }

        using AnonymousPipeServerStream input = new(PipeDirection.Out, HandleInheritability.None);
        using AnonymousPipeServerStream output = new(PipeDirection.In, HandleInheritability.None);
        using AnonymousPipeServerStream error = new(PipeDirection.In, HandleInheritability.None);
        StartedProgram program = WindowsCommandStart.Start(
            start.FileName,
            GoCommandLine.Join(words),
            start.Environment,
            new StandardHandles(input.ClientSafePipeHandle, output.ClientSafePipeHandle, error.ClientSafePipeHandle),
            directory: start.WorkingDirectory.Length == 0 ? null : start.WorkingDirectory);
        input.DisposeLocalCopyOfClientHandle();
        output.DisposeLocalCopyOfClientHandle();
        error.DisposeLocalCopyOfClientHandle();
        return this.ReadToEnd(program, input, output, error, standardInput, combineOutput);
    }

    /// <summary>Runs a program with .NET's <c>Process</c>, off Windows, where the C library cannot start it in a directory.</summary>
    private string? RunProcess(ProcessStartInfo start, string? standardInput, bool combineOutput)
    {
        start.RedirectStandardInput = true;
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        using Process process = Process.Start(start)!;
        StartedProgram program = new(process.WaitForExit, () => process.ExitCode, () => process.Kill(entireProcessTree: true));
        return this.ReadToEnd(program, process.StandardInput.BaseStream, process.StandardOutput.BaseStream, process.StandardError.BaseStream, standardInput, combineOutput);
    }

    private string? ReadToEnd(StartedProgram program, Stream input, Stream output, Stream errorOutput, string? standardInput, bool combineOutput)
    {
        CopyInBackground(new MemoryStream(MillerTextEncoding.Instance.GetBytes(standardInput ?? string.Empty)), input);
        using StreamReader outputReader = new(output, MillerTextEncoding.Instance, detectEncodingFromByteOrderMarks: false);
        using StreamReader errorReader = new(errorOutput, MillerTextEncoding.Instance, detectEncodingFromByteOrderMarks: false);

        // On a thread of its own: the pipe cannot be read without a thread waiting, and the pool's are not to wait for a program (ADR-0508).
        Task<string> error = Task.Factory.StartNew(errorReader.ReadToEnd, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        return this.WaitOrStop(
            () =>
            {
                string text = outputReader.ReadToEnd();
                program.WaitForEnd(Timeout.InfiniteTimeSpan);
                return program.ExitCode() != 0 ? null : combineOutput ? text + error.GetAwaiter().GetResult() : text;
            },
            program.Stop,
            program.WaitForEnd);
    }

    /// <summary>Waits for a program, and once the run is cancelled stops it and everything it started instead.</summary>
    private string? WaitOrStop(Func<string?> wait, Action stop, Func<TimeSpan, bool> waitForEnd)
    {
        try
        {
            return calls.Call(wait);
        }
        catch (OperationCanceledException)
        {
            StopQuietly(stop);
            waitForEnd(TimeToEndWhenStopped);
            throw;
        }
    }

    private static void StopQuietly(Action stop)
    {
        try
        {
            stop();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception or AggregateException)
        {
            // It ended by itself meanwhile.
        }
    }
}
