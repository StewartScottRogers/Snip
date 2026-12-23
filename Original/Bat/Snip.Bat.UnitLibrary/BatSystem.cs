using Snip.Bat.ColourSchemes;
using Snip.Bat.Decorations.Changes;
using Snip.Bat.Diagnostics;
using Snip.Bat.Pager;
using Snip.Bat.UserFiles;

namespace Snip.Bat;

/// <summary>Everything outside the process that <c>snip view</c> reads, changes or starts, as seams: the environment, the config file,
/// the input files, bat's files in the user's profile, Git repositories, the pager, the terminal, the clock, the working directory and bat's default directories.</summary>
/// <param name="ReadVariable">Reads an environment variable, or <see langword="null"/> when it is not set.</param>
/// <param name="ReadTextFile">Reads a text file (bat's config file), or <see langword="null"/> when it does not exist.</param>
/// <param name="Files">Reads the FILE arguments.</param>
/// <param name="UserFiles">Reads and changes the config file and the cache directory.</param>
/// <param name="ReadLineChanges">Reads a file's changes against the Git index, for the <c>changes</c> column and <c>--diff</c>: each changed line's number and change, or <see langword="null"/> outside a repository.</param>
/// <param name="Pagers">Starts the pager.</param>
/// <param name="Terminal">The terminal, asked for its width and colour scheme.</param>
/// <param name="Clock">Times the wait for the terminal's answer.</param>
/// <param name="ReadPlatform">Reads what <c>--diagnostic</c> says of the machine.</param>
/// <param name="CurrentDirectory">Reads the working directory relative paths start from.</param>
/// <param name="Windows">Whether this is Windows: backslashes separate folders and completion scripts end lines in CRLF.</param>
/// <param name="DefaultConfigDirectory">bat's config directory when <c>BAT_CONFIG_DIR</c> is not set.</param>
/// <param name="DefaultCacheDirectory">bat's cache directory when <c>BAT_CACHE_PATH</c> is not set.</param>
internal sealed record BatSystem(
    Func<string, string?> ReadVariable,
    Func<string, string?> ReadTextFile,
    IBatFiles Files,
    IBatUserFiles UserFiles,
    Func<string, IReadOnlyDictionary<int, LineChange>?> ReadLineChanges,
    IPagerProcesses Pagers,
    IBatTerminal Terminal,
    TimeProvider Clock,
    Func<BatPlatform> ReadPlatform,
    Func<string> CurrentDirectory,
    bool Windows,
    string DefaultConfigDirectory,
    string DefaultCacheDirectory)
{
    /// <summary>Gets the config directory: <c>BAT_CONFIG_DIR</c>, else the default.</summary>
    public string ConfigDirectory => ReadVariable("BAT_CONFIG_DIR") ?? DefaultConfigDirectory;

    /// <summary>Gets the cache directory: <c>BAT_CACHE_PATH</c>, else the default.</summary>
    public string CacheDirectory => ReadVariable("BAT_CACHE_PATH") ?? DefaultCacheDirectory;

    /// <summary>Gets the config file: <c>BAT_CONFIG_PATH</c>, else <c>config</c> in the config directory.</summary>
    public string ConfigFile => ReadVariable("BAT_CONFIG_PATH") ?? Path.Combine(ConfigDirectory, "config");

    /// <summary>Gets the config file bat reads for every user.</summary>
    public string SystemConfigFile => Windows ? @"C:\ProgramData\bat\config" : "/etc/bat/config";

    /// <summary>Reads a whole text file, as bat reads its config file.</summary>
    /// <param name="path">The file's path.</param>
    /// <returns>The text, or <see langword="null"/> when there is no file.</returns>
    public static string? ReadTextFileIfExists(string path) => File.Exists(path) ? File.ReadAllText(path) : null;

    /// <summary>The process's own environment, disk and directories.</summary>
    /// <returns>The system.</returns>
    public static BatSystem ForThisProcess()
    {
        bool windows = OperatingSystem.IsWindows();
        Func<string, string?> readVariable = Environment.GetEnvironmentVariable;
        return new BatSystem(
            readVariable,
            ReadTextFileIfExists,
            new DiskBatFiles(windows),
            new DiskBatUserFiles(windows),
            path => GitLineChanges.Read(path, new DiskGitRepositoryFiles()),
            new SystemPagerProcesses(),
            new SystemBatTerminal(),
            TimeProvider.System,
            SystemBatPlatform.Read,
            () => Environment.CurrentDirectory,
            windows,
            BatDirectories.DefaultConfigDirectory(windows, readVariable, Environment.GetFolderPath),
            BatDirectories.DefaultCacheDirectory(windows, readVariable, Environment.GetFolderPath));
    }
}
