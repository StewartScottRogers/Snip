using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Snip.Gdu.Tui.Processes;

/// <summary>Starts real processes.</summary>
[ExcludeFromCodeCoverage(Justification = "Starts real child processes, which a unit test may not; finding the program is ProgramSearch, which is tested.")]
internal sealed class SystemChildProcesses : IChildProcesses
{
    private readonly ProgramSearch search = new(OperatingSystem.IsWindows(), Environment.GetEnvironmentVariable, IsProgram);

    /// <inheritdoc/>
    public string? Find(string name) => search.Find(name);

    /// <inheritdoc/>
    public ChildProcessResult RunOnTerminal(ChildProcessRequest request)
    {
        using Process process = NewProcess(request, isOnTerminal: true);
        if (FailureToStart(process, request) is string failure)
        {
            return new ChildProcessResult(failure);
        }

        process.WaitForExit();
        return new ChildProcessResult(FailureOf(process));
    }

    /// <inheritdoc/>
    public ChildProcessResult Run(ChildProcessRequest request)
    {
        using Process process = NewProcess(request, isOnTerminal: false);
        StringBuilder errorOutput = new();
        process.ErrorDataReceived += (_, line) => errorOutput.Append(line.Data is null ? string.Empty : line.Data + "\n");
        if (FailureToStart(process, request) is string failure)
        {
            return new ChildProcessResult(failure);
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        SendInput(process, request.Input);
        process.WaitForExit();
        return new ChildProcessResult(FailureOf(process), errorOutput.ToString());
    }

    /// <inheritdoc/>
    public ChildProcessResult Start(ChildProcessRequest request)
    {
        // Not disposed: its output is read, and thrown away, for as long as both run.
        Process process = NewProcess(request, isOnTerminal: false);
        if (FailureToStart(process, request) is string failure)
        {
            process.Dispose();
            return new ChildProcessResult(failure);
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        SendInput(process, string.Empty);
        return new ChildProcessResult(null);
    }

    private static Process NewProcess(ChildProcessRequest request, bool isOnTerminal)
    {
        ProcessStartInfo start = new()
        {
            UseShellExecute = false,
            RedirectStandardInput = !isOnTerminal,
            RedirectStandardOutput = !isOnTerminal,
            RedirectStandardError = !isOnTerminal,
            StandardInputEncoding = isOnTerminal ? null : new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        };
        foreach (string argument in request.Arguments)
        {
            start.ArgumentList.Add(argument);
        }

        foreach ((string name, string value) in request.Variables)
        {
            start.Environment[name] = value;
        }

        return new Process { StartInfo = start };
    }

    private string? FailureToStart(Process process, ChildProcessRequest request)
    {
        if (search.Find(request.Program) is not string path)
        {
            return search.NotFoundText(request.Program);
        }

        process.StartInfo.FileName = path;
        try
        {
            process.Start();
            return null;
        }
        catch (Win32Exception failure)
        {
            // .NET's own message names the working directory; Go gives the system's text, in lower case on Unix.
            string reason = Marshal.GetPInvokeErrorMessage(failure.NativeErrorCode);
            return $"fork/exec {path}: {(OperatingSystem.IsWindows() ? reason : char.ToLowerInvariant(reason[0]) + reason[1..])}";
        }
    }

    private static string? FailureOf(Process process) =>
        process.ExitCode == 0 ? null : string.Create(CultureInfo.InvariantCulture, $"exit status {process.ExitCode}");

    private static void SendInput(Process process, string input)
    {
        try
        {
            process.StandardInput.Write(input);
            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // It ended without reading all of it.
        }
    }

    private static bool IsProgram(string path)
    {
        const UnixFileMode Execute = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
        return File.Exists(path) && (OperatingSystem.IsWindows() || (File.GetUnixFileMode(path) & Execute) != 0);
    }
}
