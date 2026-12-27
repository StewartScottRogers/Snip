using System.Collections;
using System.Runtime.InteropServices;
using Snip.Cancellation;
using Snip.Jq.Builtins.Dates;
using Snip.Jq.Evaluator.Engine;
using Snip.UserSettings;

namespace Snip.Jq;

/// <summary>
/// Everything outside the process that <c>snip json</c> reads, as seams: the environment, the files (input files,
/// <c>-f</c> programs, <c>--slurpfile</c>/<c>--rawfile</c> and modules), the platform and the clock.
/// </summary>
/// <param name="ReadVariable">Reads an environment variable, or <see langword="null"/> when it is not set.</param>
/// <param name="ReadEnvironment">Reads every environment variable, for <c>env</c> and <c>$ENV</c>.</param>
/// <param name="Files">The files jq opens.</param>
/// <param name="Windows">
/// Whether this is Windows, where jq-1.8.2's build reads and writes in text mode (CR LF), lists <c>-b</c> in its help
/// and finds the home directory through <c>USERPROFILE</c> too.
/// </param>
/// <param name="RuntimeIdentifier">The .NET runtime identifier, which picks the release binary's <c>--build-configuration</c>.</param>
/// <param name="JqOrigin">The directory of the running application: <c>$ORIGIN</c> and <c>get_jq_origin</c>.</param>
/// <param name="Clock">The clock <c>now</c> reads and the local time zone the date builtins use, unless <c>TZ</c> or a zone file says otherwise.</param>
internal sealed record JqSystem(
    Func<string, string?> ReadVariable,
    Func<IEnumerable<KeyValuePair<string, string>>> ReadEnvironment,
    IJqFiles Files,
    bool Windows,
    string RuntimeIdentifier,
    string JqOrigin,
    TimeProvider Clock)
{
    /// <summary>Gets how deep a program may recurse, in jq generators alive at once.</summary>
    public int GeneratorLimit { get; init; } = JqRunContext.DefaultGeneratorLimit;

    /// <summary>Gets what reads a time zone file for the date builtins, or <see langword="null"/> to use the clock's zone alone.</summary>
    public Func<string, byte[]?>? ReadZoneFile { get; init; }

    /// <summary>
    /// Gets the home directory as jq-1.8.2's <c>get_home</c> finds it: <c>HOME</c>; on Windows then
    /// <c>USERPROFILE</c>, then <c>HOMEDRIVE</c> and <c>HOMEPATH</c>; else none.
    /// </summary>
    public string? Home => ReadVariable("HOME") ?? (Windows ? WindowsProfileHome() : null);

    /// <summary>The process's own environment, disk, platform and clock.</summary>
    /// <param name="calls">The run's calls, which its cancellation stops.</param>
    /// <returns>The system.</returns>
    public static JqSystem ForOneRun(CancellableCalls calls)
    {
        bool windows = OperatingSystem.IsWindows();
        return new JqSystem(
            UserSettingsGate.ReadVariable,
            ReadProcessEnvironment,
            new JqDiskFiles(windows, calls),
            windows,
            RuntimeInformation.RuntimeIdentifier,
            Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory),
            TimeProvider.System)
        {
            ReadZoneFile = JqZoneSource.ReadDiskFile,
        };
    }

    private static IEnumerable<KeyValuePair<string, string>> ReadProcessEnvironment()
    {
        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            yield return new KeyValuePair<string, string>((string)entry.Key, (string)entry.Value!);
        }
    }

    private string? WindowsProfileHome()
    {
        string? homePath = ReadVariable("HOMEPATH");
        return ReadVariable("USERPROFILE") ?? (homePath is null ? null : (ReadVariable("HOMEDRIVE") ?? string.Empty) + homePath);
    }
}
