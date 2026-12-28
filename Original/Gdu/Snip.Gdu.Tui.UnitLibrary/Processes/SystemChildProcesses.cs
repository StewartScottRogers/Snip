using System.Collections;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Snip.ProgramStart;
using Snip.SideEffects;
using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Processes;

/// <summary>Starts real processes, each only once <see cref="SideEffectGate"/> allows it.</summary>
[ExcludeFromCodeCoverage(Justification = "Starts real child processes, which a unit test may not; finding the program is GoProgramSearch in Snip.ProgramStart, which is tested.")]
internal sealed class SystemChildProcesses : IChildProcesses
{
    private readonly GoProgramSearch search = new(ProgramFileSystem.OfThisProcess);

    /// <inheritdoc/>
    public string? Find(string name) => search.Find(name).Path;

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

        if (request.DiscardsOutput)
        {
            // Read so that it can write as much as it likes, but not waited for: WaitForExit waits only for the two reads below.
            _ = process.StandardOutput.BaseStream.CopyToAsync(Stream.Null);
            _ = process.StandardError.BaseStream.CopyToAsync(Stream.Null);
        }
        else
        {
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }

        SendInput(process, request.Input);
        process.WaitForExit();
        return new ChildProcessResult(FailureOf(process), errorOutput.ToString());
    }

    /// <inheritdoc/>
    public ChildProcessResult Start(ChildProcessRequest request) =>
        OperatingSystem.IsWindows() ? StartOnWindows(request) : new ChildProcessResult(StartDetached(request));

    private string? StartDetached(ChildProcessRequest request)
    {
        if (FailureToFind(request, out string path) is string failure)
        {
            return failure;
        }

        // /dev/null and not Process's pipes, which break when snip ends and with them a program still writing to them; and
        // UnixSpawn gives an argument that is not UTF-8 as it is, where Process would name another file (ADR-0312).
        UnixSpawnRequest spawn = new(path, [request.Program, .. request.Arguments], [.. EnvironmentOf(request)])
        {
            StreamsAreNullDevice = true,
            BlocksNoSignal = true,
        };
        int error = UnixSpawn.Start(spawn, out _);
        return error == 0 ? null : FailureText(path, error);
    }

    private static IEnumerable<string> EnvironmentOf(ChildProcessRequest request) => Environment.GetEnvironmentVariables()
        .Cast<DictionaryEntry>()
        .Where(variable => !request.Variables.ContainsKey((string)variable.Key))
        .Select(variable => $"{variable.Key}={variable.Value}")
        .Concat(request.Variables.Select(variable => $"{variable.Key}={variable.Value}"));

    private ChildProcessResult StartOnWindows(ChildProcessRequest request)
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
        if (FailureToFind(request, out string path) is string refusal)
        {
            return refusal;
        }

        if (ChildExitSignal.FindWaitRefusal(request.Program) is string unwaitable)
        {
            return unwaitable;
        }

        process.StartInfo.FileName = ProgramStartName.For(request.Program, path, ProgramFileSystem.OfThisProcess);
        try
        {
            process.Start();
            return null;
        }
        catch (Win32Exception failure)
        {
            // .NET's own message names the working directory; Go gives the system's text.
            return FailureText(path, failure.NativeErrorCode);
        }
    }

    private string? FailureToFind(ChildProcessRequest request, out string path)
    {
        path = string.Empty;
        if (SideEffectGate.FindProgramRefusal(request.Program) is string refusal)
        {
            return refusal;
        }

        GoProgramLookup lookup = search.Find(request.Program);
        path = lookup.Path ?? string.Empty;
        return lookup.Failure;
    }

    private static string FailureText(string path, int error) => $"fork/exec {path}: {GoSystemError.Text(error)}";

    private static string? FailureOf(Process process) =>
        process.ExitCode == 0 ? null : string.Create(CultureInfo.InvariantCulture, $"exit status {process.ExitCode}");

    private static void SendInput(Process process, string input)
    {
        try
        {
            process.StandardInput.BaseStream.Write(PathBytes.Of(input));
            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // It ended without reading all of it.
        }
    }
}
