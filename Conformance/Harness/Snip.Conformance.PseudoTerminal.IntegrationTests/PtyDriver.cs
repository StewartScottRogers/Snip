using System.Diagnostics;
using System.Globalization;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.PseudoTerminal;

/// <summary>
/// Runs a program under a pseudo-terminal, performs a <see cref="PtyScript"/> on it and collects what
/// it showed and wrote (ADR-0161). The pseudo-terminal is util-linux's <c>script</c>, so it works on Linux only: a
/// test ends Inconclusive when <see cref="FindUnavailableReason"/> gives a reason.
/// </summary>
/// <remarks>
/// Standard output goes to a file unless <see cref="StandardOutputIsTerminal"/> is set, so the terminal carries only the screen;
/// standard error stays on the terminal.
/// The terminal echoes keys until the program turns that off, and a line feed does not return the carriage
/// (<c>-onlcr</c>), as <c>AnsiScreen</c> expects.
/// </remarks>
/// <param name="size">The terminal's columns and rows at the start; <see cref="PtyScript.Resize"/> changes them.</param>
public sealed class PtyDriver(TerminalSize size)
{
    // Set before the command's own variables, so the developer's settings never reach the program; null removes one.
    private static readonly Dictionary<string, string?> NeutralEnvironment = new()
    {
        ["TERM"] = "xterm-256color",
        ["SHELL"] = "/bin/sh",
        ["FZF_DEFAULT_OPTS"] = string.Empty,
        ["FZF_DEFAULT_OPTS_FILE"] = string.Empty,
        ["FZF_DEFAULT_COMMAND"] = null,
        ["COLORTERM"] = null,
        ["NO_COLOR"] = null,
        ["COLUMNS"] = null,
        ["LINES"] = null,
        ["TMUX"] = null,
    };

    /// <summary>
    /// Gets a value indicating whether the program reads standard input from the terminal, as <c>cat</c> does with no
    /// file. When false, the default, it reads <see cref="ProcessCommand.StandardInput"/> from a file.
    /// </summary>
    public bool StandardInputIsTerminal { get; init; }

    /// <summary>
    /// Gets a value indicating whether standard output is the terminal, as a program that draws on it needs (gdu). The result's
    /// <see cref="PtyResult.StandardOutput"/> is then empty.
    /// </summary>
    public bool StandardOutputIsTerminal { get; init; }

    /// <summary>Says why no program can be driven here.</summary>
    /// <returns>The reason, for <c>Assert.Inconclusive</c>, or null when the driver works.</returns>
    public static string? FindUnavailableReason()
    {
        if (!OperatingSystem.IsLinux())
        {
            return "The pseudo-terminal driver runs on Linux only (ADR-0161).";
        }

        return FindScriptProgram() is null ? "The pseudo-terminal driver needs util-linux's script, which is not on PATH." : null;
    }

    /// <summary>
    /// Starts a program and gives the running session, for a test that acts on it between waits, as one that compares two
    /// programs key by key does. Both <see cref="StandardInputIsTerminal"/> and <see cref="StandardOutputIsTerminal"/> must be set,
    /// and <see cref="ProcessCommand.StandardInput"/> is not given to the program.
    /// </summary>
    /// <param name="command">The program, with its arguments, directory and environment.</param>
    /// <param name="cancellation">Stops waiting for the start and kills what was started.</param>
    /// <returns>The running session; disposing it kills the program if it still runs.</returns>
    /// <exception cref="InvalidOperationException">The driver cannot run here, or standard input or output is not the terminal.</exception>
    public async Task<PtySession> StartAsync(ProcessCommand command, CancellationToken cancellation)
    {
        if (!StandardInputIsTerminal || !StandardOutputIsTerminal)
        {
            throw new InvalidOperationException("A session that is handed out has no files for standard input and output: both must be the terminal.");
        }

        string scriptProgram = FindScriptProgram() ?? throw new InvalidOperationException(FindUnavailableReason());
        string shellCommand = ShellCommandFor(command, inputPath: null, outputPath: null);
        return await ScriptPtySession.StartAsync(StartInfoFor(scriptProgram, shellCommand, command), size, cancellation);
    }

    /// <summary>Runs a program to its end, or kills it when it is still running at the script's exit timeout.</summary>
    /// <param name="command">The program, with its arguments, directory, input and environment.</param>
    /// <param name="script">The steps to perform while it runs.</param>
    /// <param name="cancellation">Kills the program and ends the run.</param>
    /// <returns>What the program produced.</returns>
    /// <exception cref="TimeoutException">A text the script waits for did not appear in time; the program was killed.</exception>
    /// <exception cref="InvalidOperationException">The driver cannot run here, or the program exited before a text the script waits for.</exception>
    public async Task<PtyResult> RunAsync(ProcessCommand command, PtyScript script, CancellationToken cancellation)
    {
        string scriptProgram = FindScriptProgram() ?? throw new InvalidOperationException(FindUnavailableReason());
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-pty-");
        try
        {
            string inputPath = Path.Combine(temporary.FullName, "input");
            string outputPath = Path.Combine(temporary.FullName, "output");
            await File.WriteAllBytesAsync(inputPath, command.StandardInput, cancellation);
            await File.WriteAllBytesAsync(outputPath, [], cancellation);
            string shellCommand = ShellCommandFor(command, StandardInputIsTerminal ? null : inputPath, StandardOutputIsTerminal ? null : outputPath);

            await using ScriptPtySession session = await ScriptPtySession.StartAsync(StartInfoFor(scriptProgram, shellCommand, command), size, cancellation);
            foreach (Func<PtySession, CancellationToken, Task> step in script.Steps)
            {
                await step(session, cancellation);
            }

            bool exited = await session.WaitForExitAsync(script.ExitTimeout, cancellation);
            if (!exited)
            {
                await session.KillAsync();
            }

            return await session.CollectResultAsync(await File.ReadAllBytesAsync(outputPath, cancellation), wasKilled: !exited);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private static string? FindScriptProgram() =>
        !OperatingSystem.IsLinux()
            ? null
            : (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Select(folder => Path.Combine(folder, "script"))
                .FirstOrDefault(File.Exists);

    private static ProcessStartInfo StartInfoFor(string scriptProgram, string shellCommand, ProcessCommand command)
    {
        // -q: no start and end messages; -e: exit with the program's exit code; /dev/null: keep no typescript.
        ProcessStartInfo startInfo = new(scriptProgram, ["-q", "-e", "-c", shellCommand, "/dev/null"])
        {
            WorkingDirectory = command.WorkingDirectory,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach ((string name, string? value) in NeutralEnvironment.Concat(command.Environment))
        {
            startInfo.Environment.Remove(name);
            if (value is not null)
            {
                startInfo.Environment[name] = value;
            }
        }

        return startInfo;
    }

    // exec keeps the shell's process ID, which leads the pseudo-terminal's process group, for the program itself.
    private string ShellCommandFor(ProcessCommand command, string? inputPath, string? outputPath)
    {
        string program = string.Join(' ', command.Arguments.Prepend(command.ExecutablePath).Select(QuoteForShell));
        string input = inputPath is null ? string.Empty : $" < {QuoteForShell(inputPath)}";
        string output = outputPath is null ? string.Empty : $" > {QuoteForShell(outputPath)}";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"stty rows {size.Rows} cols {size.Columns} -onlcr echo; {ScriptPtySession.StartReportCommand}; exec {program}{input}{output}");
    }

    private static string QuoteForShell(string word) => $"'{word.Replace("'", @"'\''", StringComparison.Ordinal)}'";
}
