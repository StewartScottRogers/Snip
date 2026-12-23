using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Snip.Miller.Dsl.Functions;
using Snip.SideEffects;

namespace Snip.Miller;

/// <summary>
/// Real child processes, as mlr 6.24.0 starts them: <c>system</c> and <c>| command</c> through the shell
/// (<c>cmd /c</c> on Windows, <c>/bin/sh -c</c> elsewhere), <c>exec</c> directly. A piped command's standard output
/// and standard error are snip's own.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Starts real child processes, which a unit test cannot; the command's tests inject a fake.")]
internal sealed class MillerProcesses : IMillerProcesses
{
    /// <inheritdoc/>
    public string? HostName => Environment.MachineName;

    /// <inheritdoc/>
    public string OperatingSystemName => OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "darwin" : "linux";

    /// <inheritdoc/>
    public string? RunShellCommand(string commandLine)
    {
        ProcessStartInfo start = ShellStart(commandLine);
        start.RedirectStandardOutput = true;
        return Run(start, null, combineOutput: false);
    }

    /// <inheritdoc/>
    public string? RunProgram(MillerProgramRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        SideEffectGate.ThrowIfProgramRefused(request.Program);
        ProcessStartInfo start = new(request.Program) { RedirectStandardOutput = true, UseShellExecute = false };
        foreach (string argument in request.Arguments)
        {
            start.ArgumentList.Add(argument);
        }

        if (request.Environment is not null)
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
        ProcessStartInfo start = ShellStart(command);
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

    private static ProcessStartInfo ShellStart(string commandLine)
    {
        SideEffectGate.ThrowIfProgramRefused(commandLine);
        (string shell, string flag) = Shell();
        ProcessStartInfo start = new(shell);
        start.ArgumentList.Add(flag);
        start.ArgumentList.Add(commandLine);
        start.UseShellExecute = false;
        return start;
    }

    /// <summary>
    /// The shell mlr 6.24.0 runs commands through (<c>pkg/platform/shellrun_windows.go</c>): <c>/bin/sh -c</c>
    /// outside Windows; on Windows <c>sh -c</c> from the PATH inside MSYS2 (<c>MSYSTEM</c> set), else
    /// <c>%COMSPEC% /c</c>, falling back to <c>C:\Windows\System32\cmd.exe</c>.
    /// </summary>
    private static (string Shell, string Flag) Shell()
    {
        if (!OperatingSystem.IsWindows())
        {
            return ("/bin/sh", "-c");
        }

        string? msysShell = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MSYSTEM")) ? null : FindOnPath("sh.exe");
        if (msysShell is not null)
        {
            return (msysShell, "-c");
        }

        string? comspec = Environment.GetEnvironmentVariable("COMSPEC");
        return (string.IsNullOrEmpty(comspec) ? @"C:\Windows\System32\cmd.exe" : comspec, "/c");
    }

    private static string? FindOnPath(string program) =>
        (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(directory => Path.Combine(directory, program))
            .FirstOrDefault(File.Exists);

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
