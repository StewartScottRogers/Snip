using System.Runtime.InteropServices;
using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Dsl.Functions;

namespace Snip.Miller;

/// <summary>
/// Everything outside itself that one <c>snip data</c> run reads and writes, as seams: the environment (<c>MLRRC</c>,
/// <c>HOME</c>, <c>TZ</c>, <c>MLR_*</c> and the DSL's <c>ENV</c>), the files (input files, <c>.mlrrc</c>, <c>-s</c>,
/// <c>put -f</c>, redirects and <c>stat</c>), the processes (<c>system</c>, <c>exec</c>, <c>| command</c>), the time
/// zones and the clock.
/// </summary>
/// <param name="Environment">The run's environment variables.</param>
/// <param name="Files">The files.</param>
/// <param name="Processes">The commands the DSL runs.</param>
/// <param name="TimeZones">The time zones the DSL's local-time functions find by name.</param>
/// <param name="Clock">The clock.</param>
/// <param name="Platform">Go's name of the platform, such as <c>windows/amd64</c>, which <c>mlr version</c> prints.</param>
internal sealed record MillerSystem(
    IDslEnvironmentVariables Environment,
    IMillerFiles Files,
    IMillerProcesses Processes,
    IMillerTimeZoneLookup TimeZones,
    TimeProvider Clock,
    string Platform)
{
    /// <summary>The surroundings of one run: its own copy of the process's environment variables, which the programs it starts get, and the real disk, time zones and clock.</summary>
    /// <returns>The system.</returns>
    public static MillerSystem ForOneRun()
    {
        MillerRunEnvironment variables = MillerRunEnvironment.CopyOfThisProcess();
        string platform = GoPlatformName(RuntimeInformation.RuntimeIdentifier);
        return new MillerSystem(
            variables,
            new MillerDiskFiles(OperatingSystem.IsWindows()),
            new MillerProcesses(variables),
            new MillerSystemTimeZones(platform),
            TimeProvider.System,
            platform);
    }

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
