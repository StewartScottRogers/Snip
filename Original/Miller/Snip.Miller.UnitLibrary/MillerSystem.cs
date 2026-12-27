using System.Runtime.InteropServices;
using Snip.Cancellation;
using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Dsl.Functions;
using Snip.ProgramStart;
using Snip.StandardStreams;

namespace Snip.Miller;

/// <summary>
/// Everything outside itself that one <c>snip data</c> run reads and writes, as seams: the environment (<c>MLRRC</c>,
/// <c>HOME</c>, <c>TZ</c>, <c>MLR_*</c> and the DSL's <c>ENV</c>), the files (input files, <c>.mlrrc</c>, <c>-s</c>,
/// <c>put -f</c>, redirects and <c>stat</c>), the processes (<c>system</c>, <c>exec</c>, <c>| command</c>, <c>--prepipe</c>), the time
/// zones, the clock, and what the run's standard output and standard error are.
/// </summary>
/// <param name="Environment">The run's environment variables.</param>
/// <param name="Files">The files.</param>
/// <param name="Processes">The commands the run starts.</param>
/// <param name="TimeZones">The time zones the DSL's local-time functions find by name.</param>
/// <param name="Clock">The clock.</param>
/// <param name="Platform">Go's name of the platform, such as <c>windows/amd64</c>, which <c>mlr version</c> prints.</param>
/// <param name="IsTerminal">Whether a run's standard output is a terminal, which only the process's own can be.</param>
/// <param name="IsProcessOutput">Whether a run's standard output is the process's own; not so in the .NET API and the MCP server.</param>
/// <param name="CommandLine">Gives the command line of the process as one text, with its quotes. Only for a run whose arguments come from it.</param>
internal sealed record MillerSystem(
    IDslEnvironmentVariables Environment,
    IMillerFiles Files,
    IMillerProcesses Processes,
    IMillerTimeZoneLookup TimeZones,
    TimeProvider Clock,
    string Platform,
    Func<TextWriter, bool> IsTerminal,
    Func<TextWriter, bool> IsProcessOutput,
    Func<string> CommandLine)
{
    /// <summary>Gets what tells whether a run's standard error is a terminal.</summary>
    public required Func<TextWriter, bool> ErrorIsTerminal { get; init; }

    /// <summary>The surroundings of one run: its own copy of the process's environment variables, which the programs it starts get, and the real disk, time zones and clock.</summary>
    /// <param name="calls">Makes what the run waits for stop when the run is cancelled.</param>
    /// <returns>The system.</returns>
    public static MillerSystem ForOneRun(CancellableCalls calls)
    {
        MillerRunEnvironment variables = MillerRunEnvironment.CopyOfThisProcess();
        MillerDiskFiles files = new(OperatingSystem.IsWindows(), calls: calls);
        string platform = GoPlatformName(RuntimeInformation.RuntimeIdentifier);
        return new MillerSystem(
            variables,
            files,
            new NonUtf8CommandRefusingProcesses(new MillerProcesses(variables, files.OpenExisting, calls), OperatingSystem.IsWindows(), variables.CopyTo),
            new MillerSystemTimeZones(platform, readZoneInfo: () => variables.Get("ZONEINFO"), goRoot: variables.Get("GOROOT")),
            TimeProvider.System,
            platform,
            output => IsProcessTerminal(output, Console.Out, Console.IsOutputRedirected, MsysTerminal.IsWrittenToBy(output)),
            ProcessStandardStreams.IsWrittenToBy,
            WindowsCommandLine.OfThisProcess)
        {
            ErrorIsTerminal = error => IsProcessTerminal(error, Console.Error, Console.IsErrorRedirected, isMsysTerminal: false),
        };
    }

    /// <summary>
    /// Tells whether a run writes to the terminal of this process: its output is the console's own writer, and that is not redirected,
    /// or it is the pipe of an MSYS terminal (ADR-0298).
    /// </summary>
    /// <param name="output">The run's standard output.</param>
    /// <param name="consoleOutput">The console's own writer.</param>
    /// <param name="consoleIsRedirected">Whether the process's standard output is a file or a pipe.</param>
    /// <param name="isMsysTerminal">Whether the output is the process's own and a pipe that MSYS2, Git Bash or Cygwin shows in its terminal.</param>
    /// <returns><see langword="true"/> at a terminal; never for the .NET API and the MCP server, which give a writer of their own.</returns>
    internal static bool IsProcessTerminal(TextWriter output, TextWriter consoleOutput, bool consoleIsRedirected, bool isMsysTerminal) =>
        isMsysTerminal || (ReferenceEquals(output, consoleOutput) && !consoleIsRedirected);

    /// <summary>Gives Go's <c>GOOS/GOARCH</c> for a .NET runtime identifier such as <c>win-x64</c>.</summary>
    /// <param name="runtimeIdentifier">The runtime identifier.</param>
    /// <returns>The platform name, such as <c>windows/amd64</c>.</returns>
    internal static string GoPlatformName(string runtimeIdentifier)
    {
        string[] parts = runtimeIdentifier.Split('-');
        string system = parts[0] switch
        {
            "win" => "windows",
            "osx" => "darwin",
            _ => parts[0],
        };
        string architecture = parts[^1] switch
        {
            "x64" => "amd64",
            "x86" => "386",
            _ => parts[^1],
        };
        return system + "/" + architecture;
    }
}
