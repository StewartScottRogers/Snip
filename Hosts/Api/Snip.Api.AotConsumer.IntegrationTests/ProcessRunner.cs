using System.Diagnostics;
using System.Text;

namespace Snip.Api.AotConsumer;

/// <summary>What a child process wrote and how it ended.</summary>
/// <param name="ExitCode">The exit code.</param>
/// <param name="Output">Standard output and standard error, in the order they arrived.</param>
/// <param name="StandardOutput">Standard output alone.</param>
/// <param name="StandardError">Standard error alone.</param>
internal sealed record ProcessOutcome(int ExitCode, string Output, string StandardOutput, string StandardError);

/// <summary>Runs a child process to completion and captures its output.</summary>
internal static class ProcessRunner
{
    /// <summary>Runs a program and waits for it.</summary>
    /// <param name="fileName">The program.</param>
    /// <param name="arguments">Its arguments.</param>
    /// <param name="workingDirectory">The directory it runs in.</param>
    /// <param name="timeout">How long to wait before killing it.</param>
    /// <param name="extraPath">A directory put at the front of PATH for the child, or null.</param>
    /// <returns>The outcome.</returns>
    public static ProcessOutcome Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory, TimeSpan timeout, string? extraPath = null)
    {
        ProcessStartInfo start = new(fileName)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_NOLOGO"] = "1";
        // Git Bash sets MSYSTEM, with which snip find writes / on Windows as fd does; the tests expect the native separator.
        start.Environment.Remove("MSYSTEM");
        // The test host is itself run by MSBuild, which leaves its own settings in the environment; a child
        // that inherits them cannot start MSBuild task hosts of its own.
        foreach (string name in start.Environment.Keys.Where(key => key.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase)).ToArray())
        {
            start.Environment.Remove(name);
        }

        if (extraPath is not null)
        {
            string current = start.Environment["PATH"] ?? string.Empty;
            start.Environment["PATH"] = extraPath + Path.PathSeparator + current;
        }

        StringBuilder both = new();
        StringBuilder standardOutput = new();
        StringBuilder standardError = new();
        object gate = new();
        using Process process = new() { StartInfo = start };
        process.OutputDataReceived += (_, e) => Append(e.Data, standardOutput);
        process.ErrorDataReceived += (_, e) => Append(e.Data, standardError);
        process.Start();
        process.StandardInput.Close();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        if (!process.WaitForExit(timeout))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            throw new TimeoutException($"'{fileName}' did not finish within {timeout}.{Environment.NewLine}{both}");
        }

        process.WaitForExit();
        lock (gate)
        {
            return new ProcessOutcome(process.ExitCode, both.ToString(), standardOutput.ToString(), standardError.ToString());
        }

        void Append(string? line, StringBuilder stream)
        {
            if (line is null)
            {
                return;
            }

            lock (gate)
            {
                both.AppendLine(line);
                stream.AppendLine(line);
            }
        }
    }
}
