using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Snip.Miller.Dsl.Functions;
using Snip.SideEffects;
using Snip.StandardStreams;

namespace Snip.Miller;

/// <summary>
/// Real child processes, as mlr 6.24.0 starts them: <c>system</c>, <c>| command</c> and <c>--prepipe</c> through the shell
/// (<c>cmd /c</c> on Windows, <c>/bin/sh -c</c> elsewhere), <c>exec</c> directly. A piped command's standard output
/// and standard error are snip's own. Each program gets the run's variables, and is found with them.
/// </summary>
/// <param name="variables">The run's environment variables.</param>
/// <param name="files">Opens the files that become a command's standard input.</param>
[ExcludeFromCodeCoverage(Justification = "Starts real child processes, which a unit test cannot; the command's tests inject a fake.")]
internal sealed class MillerProcesses(MillerRunEnvironment variables, IMillerFiles files) : IMillerProcesses
{
    private readonly MillerProgramSearch search = new(OperatingSystem.IsWindows(), variables.Get, () => Environment.CurrentDirectory, IsProgram);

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

        ProcessStartInfo start = this.ShellStart(program, flag, commandLine);
        start.RedirectStandardOutput = true;
        return Run(start, null, combineOutput: false);
    }

    /// <inheritdoc/>
    public string? RunProgram(MillerProgramRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        SideEffectGate.ThrowIfProgramRefused(request.Program);
        if (this.search.FindStartName(request.Program, Environment.GetEnvironmentVariable("PATH"), DirectoriesBeforePath()) is not string program)
        {
            return null;
        }

        ProcessStartInfo start = new(program) { RedirectStandardOutput = true, UseShellExecute = false };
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
        start.RedirectStandardError = request.CombineOutput;
        return Run(start, request.StandardInput, request.CombineOutput);
    }

    /// <inheritdoc/>
    public TextWriter Start(string command)
    {
        SideEffectGate.ThrowIfProgramRefused(command);
        (string shell, string flag) = this.Shell();
        ThrowIfOnlyAName(shell);
        ProcessStartInfo start = this.ShellStart(shell, flag, command);
        start.RedirectStandardInput = true;
        try
        {
            Process process = Process.Start(start) ?? throw new IOException($"could not start \"{command}\"");
            return new PipeWriter(process);
        }
        catch (Win32Exception exception)
        {
            throw new IOException(exception.Message, exception);
        }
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
            StartedCommandOutput output = this.StartShell(shell, flag, command, copy.ClientSafePipeHandle);
            copy.DisposeLocalCopyOfClientHandle();
            CopyInBackground(MillerInputOpener.BytesOf(standardInput), copy);
            return output;
        }

        using SafeHandle? file = inputFile is null ? null : this.OpenForCommand(inputFile);
        return this.StartShell(shell, flag, command, file);
    }

    private StartedCommandOutput StartShell(string shell, string flag, string command, SafeHandle? input)
    {
        Dictionary<string, string?> environment = [];
        variables.CopyTo(environment);
        try
        {
            return OperatingSystem.IsWindows()
                ? WindowsCommandStart.Start(shell, GoCommandLine.Join(shell, flag, command), environment, input)
                : UnixCommandStart.Start(shell, [shell, flag, command], environment, input);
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
            return ((FileStream)files.OpenInput(path)).SafeFileHandle;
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
            catch (Exception exception) when (exception is IOException or ObjectDisposedException)
            {
                // The command ended, or closed its input, before the end.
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

    /// <summary>The directories where a name is looked for before <c>PATH</c>: by <c>CreateProcess</c> on Windows, by .NET elsewhere.</summary>
    private static IEnumerable<string?> DirectoriesBeforePath()
    {
        yield return Path.GetDirectoryName(Environment.ProcessPath);
        yield return Environment.CurrentDirectory;
        if (OperatingSystem.IsWindows())
        {
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            yield return Environment.SystemDirectory;
            yield return Path.Join(windows, "System");
            yield return windows;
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

    private static string? Run(ProcessStartInfo start, string? standardInput, bool combineOutput)
    {
        start.RedirectStandardInput = standardInput is not null;
        try
        {
            using Process process = Process.Start(start)!;
            if (standardInput is not null)
            {
                process.StandardInput.Write(standardInput);
                process.StandardInput.Close();
            }

            Task<string> error = combineOutput ? process.StandardError.ReadToEndAsync() : Task.FromResult(string.Empty);
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return output + error.GetAwaiter().GetResult();
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException)
        {
            return null;
        }
    }

    /// <summary>The standard input of a piped command; disposing it closes the input and waits for the command to end.</summary>
    /// <param name="process">The command.</param>
    private sealed class PipeWriter(Process process) : TextWriter
    {
        public override System.Text.Encoding Encoding => process.StandardInput.Encoding;

        public override void Write(char value) => process.StandardInput.Write(value);

        public override void Write(string? value) => process.StandardInput.Write(value);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                process.StandardInput.Close();
                process.WaitForExit();
                process.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
