using System.Text;
using Snip.Bat.ColourSchemes;
using Snip.Bat.Decorations.Changes;
using Snip.Bat.Diagnostics;
using Snip.Bat.Options;
using Snip.Bat.Pager;
using Snip.Bat.Syntax.Selection.Mapping;
using Snip.Bat.UserFiles;
using Snip.Bat.Wildcards;
using Snip.ProgramStart;
using Snip.StandardStreams;
using Snip.UserSettings;

namespace Snip.Bat;

/// <summary>Everything outside the process that <c>snip view</c> reads, changes or starts, as seams: the environment, the config files,
/// the input files, bat's files in the user's profile, Git repositories, the pager, the terminal, the clock, the working directory and bat's default directories.</summary>
/// <param name="ReadVariable">Reads an environment variable, or <see langword="null"/> when it is not set.</param>
/// <param name="ReadConfigText">Reads a config file with its byte order mark, or <see langword="null"/> when it cannot be read as UTF-8.</param>
/// <param name="ResolvePath">Finds the canonical path of a file, or <see langword="null"/> when there is none.</param>
/// <param name="Files">Reads the FILE arguments.</param>
/// <param name="UserFiles">Reads and changes the config file and the cache directory.</param>
/// <param name="ReadLineChanges">Reads a file's changes against the Git index, for the <c>changes</c> column and <c>--diff</c>: each changed line's number and change, or <see langword="null"/> outside a repository.</param>
/// <param name="Pagers">Starts the pager.</param>
/// <param name="Terminal">The terminal, asked for its width and colour scheme.</param>
/// <param name="Clock">Times the wait for the terminal's answer.</param>
/// <param name="ReadPlatform">Reads what <c>--diagnostic</c> says of the machine.</param>
/// <param name="CurrentDirectory">Reads the working directory relative paths start from.</param>
/// <param name="Windows">Whether this is Windows: backslashes separate folders and completion scripts end lines in CRLF.</param>
/// <param name="MappingPlatform">The operating system: its builtin syntax mapping rules apply, and on macOS <c>--theme=auto:system</c> reads the appearance.</param>
/// <param name="IsProcessOutput">Whether a run's standard output is the process's own; not so in the .NET API and the MCP server.</param>
/// <param name="ReadCommandLine">Reads the command line of the process with its quotes. Only for a run whose arguments come from it.</param>
/// <param name="WildcardFiles">Finds what the wildcards in that command line match.</param>
/// <param name="DefaultConfigDirectory">bat's config directory when <c>BAT_CONFIG_DIR</c> is not set.</param>
/// <param name="DefaultCacheDirectory">bat's cache directory when <c>BAT_CACHE_PATH</c> is not set.</param>
internal sealed record BatSystem(
    Func<string, string?> ReadVariable,
    Func<string, string?> ReadConfigText,
    Func<string, string?> ResolvePath,
    IBatFiles Files,
    IBatUserFiles UserFiles,
    Func<string, IReadOnlyDictionary<int, LineChange>?> ReadLineChanges,
    IPagerProcesses Pagers,
    IBatTerminal Terminal,
    TimeProvider Clock,
    Func<BatPlatform> ReadPlatform,
    Func<string> CurrentDirectory,
    bool Windows,
    MappingPlatform MappingPlatform,
    Func<TextWriter, bool> IsProcessOutput,
    Func<string> ReadCommandLine,
    IWildcardFiles WildcardFiles,
    string DefaultConfigDirectory,
    string DefaultCacheDirectory)
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    // Fields, because the compiler caches a method given as a delegate in ForThisProcess with a branch of its own there.
    private static readonly Func<string, string?> CanonicalPathOf = CanonicalPath.Of;

    private static readonly Func<TextWriter, bool> IsOutputOfTheProcess = ProcessStandardStreams.IsWrittenToBy;
    private static readonly Func<string> CommandLineOfTheProcess = WindowsCommandLine.OfThisProcess;

    /// <summary>Gets the config directory: <c>BAT_CONFIG_DIR</c>, else the default.</summary>
    public string ConfigDirectory => ReadVariable("BAT_CONFIG_DIR") ?? DefaultConfigDirectory;

    /// <summary>Gets the cache directory: <c>BAT_CACHE_PATH</c>, else the default.</summary>
    public string CacheDirectory => ReadVariable("BAT_CACHE_PATH") ?? DefaultCacheDirectory;

    /// <summary>Gets a value indicating whether <c>cache</c> is bat's subcommand: it is not one where the working directory has a file
    /// or folder of that name, which <c>cache</c> then names (bat's clap_app.rs, measured).</summary>
    public bool HasCacheSubcommand => !Files.Exists("cache");

    /// <summary>Gets the config file: <c>BAT_CONFIG_PATH</c>, else <c>config</c> in the config directory.</summary>
    public string ConfigFile => ReadVariable("BAT_CONFIG_PATH") ?? Path.Combine(ConfigDirectory, "config");

    /// <summary>Gets the config file bat reads for every user.</summary>
    public string SystemConfigFile => Windows ? @"C:\ProgramData\bat\config" : "/etc/bat/config";

    /// <summary>Gets the two config files options come from, which read as absent where the user's settings are ignored (ADR-0440).</summary>
    public BatConfigFiles ConfigFiles => new(SystemConfigFile, DefaultConfigDirectory, UserSettingsGate.IsIgnoring ? _ => null : ReadConfigText, ResolvePath);

    /// <summary>Reads a whole file as Rust's <c>fs::read_to_string</c> does: a byte order mark stays in the text, and text that is not UTF-8 is an error.</summary>
    /// <param name="path">The file's path.</param>
    /// <returns>The text, or <see langword="null"/> on any error, which bat ignores for a config file.</returns>
    public static string? ReadUtf8TextOrNull(string path)
    {
        try
        {
            return File.Exists(path) ? StrictUtf8.GetString(File.ReadAllBytes(path)) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            return null;
        }
    }

    /// <summary>The process's own environment, disk and directories.</summary>
    /// <returns>The system.</returns>
    public static BatSystem ForThisProcess()
    {
        bool windows = OperatingSystem.IsWindows();
        Func<string, string?> readVariable = UserSettingsGate.ReadVariable;
        return new BatSystem(
            readVariable,
            ReadUtf8TextOrNull,
            CanonicalPathOf,
            new DiskBatFiles(windows),
            new DiskBatUserFiles(windows),
            path => GitLineChanges.Read(path, new DiskGitRepositoryFiles()),
            new SystemPagerProcesses(),
            new SystemBatTerminal(),
            TimeProvider.System,
            SystemBatPlatform.Read,
            () => Environment.CurrentDirectory,
            windows,
            BatBuiltinMappings.PlatformOf(windows, OperatingSystem.IsMacOS()),
            IsOutputOfTheProcess,
            CommandLineOfTheProcess,
            new DiskWildcardFiles(),
            BatDirectories.DefaultConfigDirectory(windows, readVariable, Environment.GetFolderPath),
            BatDirectories.DefaultCacheDirectory(windows, readVariable, Environment.GetFolderPath));
    }
}
