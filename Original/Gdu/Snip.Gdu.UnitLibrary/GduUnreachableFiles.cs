using Snip.Gdu.Options;
using Snip.UnixPaths;

namespace Snip.Gdu;

/// <summary>
/// Refuses, on Linux and macOS, a file that an option names and .NET would take for another: a name that is not UTF-8, or a relative one
/// in a working directory that is not (ADR-0468). The roots and <c>-i</c> are read by their bytes and are not looked at (ADR-0423).
/// </summary>
internal static class GduUnreachableFiles
{
    private static readonly (string Option, Func<GduOptions, string> Value)[] FileOptions =
    [
        ("--config-file", options => options.ConfigFile),
        ("--db", options => options.Db),
        ("--ignore-from", options => options.IgnoreFrom),
        ("--ignore-from-gitignore", options => options.IgnoreFromGitignore),
        ("--input-file", options => options.InputFile),
        ("--log-file", options => options.LogFile),
        ("--output-file", options => options.OutputFile),
    ];

    /// <summary>
    /// Looks at what the command line alone names, before any config file is read: <c>--config-file</c> itself may be the one that cannot
    /// be reached.
    /// </summary>
    /// <param name="arguments">The arguments after <c>snip disk</c>.</param>
    /// <param name="environment">The machine.</param>
    /// <returns>The line for standard error, or <see langword="null"/>; also when the command line does not parse, which the run then says.</returns>
    public static string? RefusalOfCommandLine(IReadOnlyList<string> arguments, GduEnvironment environment) =>
        GduCommandLine.Parse(environment.KeepArgumentBytes(arguments), new NoConfigFiles()).Options is GduOptions options
            ? Refusal(options, environment)
            : null;

    /// <summary>Looks at every file the options name.</summary>
    /// <param name="options">The options, those of the config files too.</param>
    /// <param name="environment">The machine.</param>
    /// <returns>The line for standard error, or <see langword="null"/>.</returns>
    public static string? Refusal(GduOptions options, GduEnvironment environment) =>
        environment.ScanFiles.IsWindows
            ? null
            : FileOptions.Select(file => RefusalOf(file.Option, file.Value(options), environment)).FirstOrDefault(refusal => refusal is not null);

    private static string? RefusalOf(string option, string path, GduEnvironment environment)
    {
        if (PathBytes.HasByteOutsideUtf8(path))
        {
            return $"snip disk: the file of {option} is not UTF-8, so the one whose name holds U+FFFD in its place could be taken for it; nothing was done.";
        }

        return IsRelativeFile(path) && UnreadableWorkingDirectory.IsNotUtf8(environment.WorkingDirectory)
            ? $"snip disk: {option} names a file from a working folder whose path is not UTF-8, so one of another folder could be taken for it; nothing was done."
            : null;
    }

    // "-" is standard input or output, and nothing is no file.
    private static bool IsRelativeFile(string path) => path is not ("" or "-") && path[0] != '/';

    /// <summary>A machine without a home directory or any file, so that only the command line is read.</summary>
    internal sealed class NoConfigFiles : IGduConfigFileSystem
    {
        /// <inheritdoc/>
        public string? SystemConfigPath => null;

        /// <inheritdoc/>
        public string? HomeDirectory(out string? error)
        {
            error = "$HOME is not defined";
            return null;
        }

        /// <inheritdoc/>
        public bool FileExists(string path) => false;

        /// <inheritdoc/>
        public GduConfigFileRead ReadFile(string path) => GduConfigFileRead.Failed("not read", notFound: true);
    }
}
