using System.Text;
using System.Text.RegularExpressions;
using System.Text.Unicode;

namespace Snip.Ignore;

/// <summary>Finds git's global excludes file where ripgrep looks for it, which is not everywhere git looks (ADR-0013).</summary>
public static class GitGlobalExcludesFile
{
    // Blanks are ASCII only and include line feeds, so a value may start on a later line. One quote may stand at either
    // end. Any other blank inside the value, a trailing comment included, stops the line from matching.
    // NonBacktracking keeps the time linear in the file's length, however many blanks it holds.
    private static readonly Regex _excludesFileSetting = new(
        "^[\t-\r ]*excludesfile[\t-\r ]*=[\t-\r ]*\"?[\t-\r ]*([^\t-\r ]+?)[\t-\r ]*\"?[\t-\r ]*$",
        RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    /// <summary>
    /// The full path of the file for <see cref="IgnoreOptions.GlobalGitIgnoreFile"/>, or null when there is nowhere to
    /// look. The path comes from the first <c>excludesFile</c> setting in <c>~/.gitconfig</c>, then in
    /// <c>git/config</c> of the configuration directory, and is otherwise <c>git/ignore</c> of that directory. Whether a
    /// file exists there is not checked. A configuration file that cannot be read counts as absent.
    /// </summary>
    /// <param name="fileSystem">Reads the configuration files.</param>
    /// <param name="workingDirectory">The full path that relative paths start at.</param>
    /// <param name="homeDirectory">
    /// The user's home directory (on Windows the one <c>USERPROFILE</c> names, not <c>HOME</c>), or null or empty when
    /// it is not known.
    /// </param>
    /// <param name="xdgConfigHome">
    /// The value of <c>XDG_CONFIG_HOME</c>. When it is null or empty, the configuration directory is <c>.config</c> in
    /// the home directory.
    /// </param>
    public static string? Locate(IIgnoreFileSystem fileSystem, string workingDirectory, string? homeDirectory, string? xdgConfigHome)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(workingDirectory);

        string? home = string.IsNullOrEmpty(homeDirectory) ? null : homeDirectory;
        string? configuration = string.IsNullOrEmpty(xdgConfigHome) ? Within(home, ".config") : xdgConfigHome;

        string? path = ReadSetting(Within(home, ".gitconfig"))
            ?? ReadSetting(Within(configuration, "git/config"))
            ?? Within(configuration, "git/ignore");
        return path is null ? null : Path.Combine(workingDirectory, path);

        string? ReadSetting(string? configurationFile) =>
            configurationFile is not null && ReadOrNull(fileSystem, Path.Combine(workingDirectory, configurationFile)) is byte[] content
                ? ExpandHome(FindExcludesFile(content), home)
                : null;
    }

    private static string? Within(string? directory, string relativePath) =>
        directory is null ? null : Path.Join(directory, relativePath);

    private static byte[]? ReadOrNull(IIgnoreFileSystem fileSystem, string path)
    {
        try
        {
            return fileSystem.ReadFile(path);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? FindExcludesFile(byte[] content)
    {
        // Latin-1 maps each byte to one character and back, so bytes elsewhere that are not UTF-8 do no harm.
        Match setting = _excludesFileSetting.Match(Encoding.Latin1.GetString(content));
        byte[] value = Encoding.Latin1.GetBytes(setting.Groups[1].Value);
        return setting.Success && Utf8.IsValid(value) ? Encoding.UTF8.GetString(value) : null;
    }

    // ripgrep replaces every tilde, not only a leading one.
    private static string? ExpandHome(string? path, string? home) =>
        home is null ? path : path?.Replace("~", home, StringComparison.Ordinal);
}
