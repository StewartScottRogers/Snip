using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Runs a program as <paramref name="runner" /> does, but gives it the null device as standard input when it is to have
/// none, and masks the elapsed times in its standard output, which differ on every run.
/// </summary>
/// <param name="runner">Runs the program; it always gives its program a pipe.</param>
/// <param name="hasStandardInput">Whether the program reads the command's standard input from a pipe.</param>
internal sealed partial class RipgrepRunner(IProcessRunner runner, bool hasStandardInput) : IProcessRunner
{
    private const string ProgramVariable = "SNIP_CONFORMANCE_PROGRAM";

    /// <inheritdoc/>
    public async Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
    {
        ProcessResult result = await runner.RunAsync(hasStandardInput ? command : WithNullDeviceAsInput(command), cancellation);

        // Latin-1 maps every byte to one character and back, so nothing but the times changes.
        string output = Encoding.Latin1.GetString(result.StandardOutput.Span);
        string masked = SecondsInStats().Replace(ElapsedInJson().Replace(output, "\"masked\":0"), "0.000000 seconds");
        return result with { StandardOutput = Encoding.Latin1.GetBytes(masked) };
    }

    private static ProcessCommand WithNullDeviceAsInput(ProcessCommand command) =>
        OperatingSystem.IsWindows() ? ThroughCmd(command) : ThroughShell(command);

    private static ProcessCommand ThroughShell(ProcessCommand command) =>
        command with { ExecutablePath = "/bin/sh", Arguments = ["-c", "exec \"$0\" \"$@\" </dev/null", command.ExecutablePath, .. command.Arguments] };

    // cmd.exe strips the outer quotes of a command line that starts with one, so the program's quoted path comes from a
    // variable, which cmd.exe expands after that.
    private static ProcessCommand ThroughCmd(ProcessCommand command)
    {
        if (command.Arguments.FirstOrDefault(argument => argument.AsSpan().ContainsAny("\"&|<>^%")) is string special)
        {
            throw new ArgumentException($"cmd.exe would change the argument '{special}'; give this case a standard input and a path.", nameof(command));
        }

        return command with
        {
            ExecutablePath = Path.Combine(Environment.SystemDirectory, "cmd.exe"),
            Arguments = ["/d", "/c", $"%{ProgramVariable}%", .. command.Arguments, "<NUL"],
            Environment = new Dictionary<string, string?>(command.Environment) { [ProgramVariable] = $"\"{command.ExecutablePath}\"" },
        };
    }

    // The per-file messages order the fields one way, the summary the other.
    [GeneratedRegex("""
        "secs":\d+,"nanos":\d+,"human":"[^"]*"|"human":"[^"]*","nanos":\d+,"secs":\d+
        """, RegexOptions.CultureInvariant)]
    private static partial Regex ElapsedInJson();

    [GeneratedRegex(@"[0-9]+\.[0-9]{6} seconds", RegexOptions.CultureInvariant)]
    private static partial Regex SecondsInStats();
}
