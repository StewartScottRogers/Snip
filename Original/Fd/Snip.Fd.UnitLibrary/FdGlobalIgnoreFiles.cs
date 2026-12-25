using Snip.Ignore;
using Snip.UserSettings;

namespace Snip.Fd;

/// <summary>
/// Finds the two ignore files that fd 10.5.2 reads for the user rather than for a directory: git's global excludes file, and
/// fd's own, <c>fd/ignore</c> in the configuration directory. fd passes over one that is not a regular file, so a named
/// pipe or a device there is never opened.
/// </summary>
/// <param name="fileSystem">Reads git's configuration files.</param>
/// <param name="readEnvironmentVariable">Reads an environment variable, or <see langword="null"/> when it is not set.</param>
/// <param name="readAccountFolder">Reads a folder of the user's account from the system, or <see langword="null"/> or an empty string when it has none.</param>
/// <param name="isRegularFile">Whether a full path leads to a regular file once links are followed.</param>
/// <param name="windows">Whether the home and configuration directories are where fd looks on Windows.</param>
internal sealed class FdGlobalIgnoreFiles(
    IIgnoreFileSystem fileSystem,
    Func<string, string?> readEnvironmentVariable,
    Func<Environment.SpecialFolder, string?> readAccountFolder,
    Func<string, bool> isRegularFile,
    bool windows)
{
    /// <summary>The files of the user this process runs as.</summary>
    public static FdGlobalIgnoreFiles ForCurrentUser { get; } = new(
        new DiskIgnoreFileSystem(), Environment.GetEnvironmentVariable, ReadAccountFolder, RegularFileCheck.LeadsToRegularFile, OperatingSystem.IsWindows());

    /// <summary>Finds git's global excludes file (ADR-0013).</summary>
    /// <param name="workingDirectory">The full path relative paths start from.</param>
    /// <returns>Its full path, or <see langword="null"/> when there is none to read.</returns>
    public string? LocateGitExcludes(string workingDirectory)
    {
        string? path = GitGlobalExcludesFile.Locate(
            fileSystem,
            workingDirectory,
            HomeDirectory(),
            readEnvironmentVariable("XDG_CONFIG_HOME"),
            readEnvironmentVariable("GIT_CONFIG_GLOBAL"),
            readEnvironmentVariable("GIT_CONFIG_SYSTEM"));
        return path is not null && isRegularFile(path) ? path : null;
    }

    /// <summary>
    /// Finds fd's own global ignore file: <c>fd/ignore</c> in <c>APPDATA</c> on Windows, and elsewhere, macOS included, in
    /// <c>XDG_CONFIG_HOME</c> when that is a full path, or else in <c>~/.config</c>. It is a setting of fd's, so there is none where the user's settings are ignored (ADR-0440).
    /// </summary>
    /// <param name="workingDirectory">The full path relative paths start from.</param>
    /// <returns>Its path as fd's errors show it, or <see langword="null"/> when there is none to read.</returns>
    public string? LocateFdIgnore(string workingDirectory)
    {
        if (UserSettingsGate.IsIgnoring || ConfigurationDirectory() is not string configuration)
        {
            return null;
        }

        string path = Path.Join(configuration, "fd", "ignore");
        return isRegularFile(Path.Combine(workingDirectory, path)) ? path : null;
    }

    /// <summary>
    /// Reads a folder of the account this process runs as. .NET answers <c>/</c> as the home of a user without an account
    /// outside Windows, where fd has none (ADR-0383).
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <returns>Its path, or <see langword="null"/> or an empty string when there is none.</returns>
    internal static string? ReadAccountFolder(Environment.SpecialFolder folder) =>
        folder == Environment.SpecialFolder.UserProfile ? AccountHomeDirectory.Find() : Environment.GetFolderPath(folder);

    private string? HomeDirectory() => VariableOrAccountFolder(windows ? "USERPROFILE" : "HOME", Environment.SpecialFolder.UserProfile);

    private string? ConfigurationDirectory()
    {
        if (windows)
        {
            return VariableOrAccountFolder("APPDATA", Environment.SpecialFolder.ApplicationData);
        }

        string? configuration = readEnvironmentVariable("XDG_CONFIG_HOME");
        if (Path.IsPathRooted(configuration))
        {
            return configuration;
        }

        return HomeDirectory() is string home ? Path.Join(home, ".config") : null;
    }

    private string? VariableOrAccountFolder(string variable, Environment.SpecialFolder folder)
    {
        string? value = readEnvironmentVariable(variable);
        string? found = string.IsNullOrEmpty(value) ? readAccountFolder(folder) : value;
        return string.IsNullOrEmpty(found) ? null : found;
    }
}
