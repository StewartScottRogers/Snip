using System.Text;
using System.Text.RegularExpressions;
using System.Text.Unicode;

using Snip.Globset;

namespace Snip.Ignore;

/// <summary>Finds git's global excludes file where ripgrep and fd look for it, which is not everywhere git looks (ADR-0013).</summary>
public static class GitGlobalExcludesFile
{
    private const string DefaultSystemConfiguration = "/etc/gitconfig";

    // Blanks are ASCII only and include line feeds, so a value may start on a later line. One quote may stand at either
    // end. Any other blank inside the value, a trailing comment included, stops the line from matching.
    // NonBacktracking keeps the time linear in the file's length, however many blanks it holds.
    private static readonly Regex _excludesFileSetting = new(
        "^[\t-\r ]*excludesfile[\t-\r ]*=[\t-\r ]*\"?[\t-\r ]*([^\t-\r ]+?)[\t-\r ]*\"?[\t-\r ]*$",
        RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    /// <summary>
    /// The full path of the file for <see cref="IgnoreOptions.GlobalGitIgnoreFile"/>, or null when there is nowhere to
    /// look. The path comes from the first <c>excludesFile</c> setting in these files, and is otherwise
    /// <c>git/ignore</c> of the configuration directory:
    /// <list type="number">
    /// <item><paramref name="repositoryConfiguration"/>, which ripgrep and fd do not have;</item>
    /// <item>the one <c>GIT_CONFIG_GLOBAL</c> names;</item>
    /// <item><c>~/.gitconfig</c>;</item>
    /// <item><c>git/config</c> of the configuration directory;</item>
    /// <item>the one <c>GIT_CONFIG_SYSTEM</c> names, or <c>/etc/gitconfig</c>.</item>
    /// </list>
    /// Whether a file exists at the path is not checked. A configuration file that cannot be read counts as absent, and so does
    /// a named pipe or a device, but for the two that a variable names (ADR-0383).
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
    /// <param name="gitConfigGlobal">The value of <c>GIT_CONFIG_GLOBAL</c>. Null or empty means not set.</param>
    /// <param name="gitConfigSystem">The value of <c>GIT_CONFIG_SYSTEM</c>. Null or empty means not set.</param>
    /// <param name="rules">
    /// Which upstream releases to follow for a <c>~</c> in the path. By default, as in fd 10.5.2, every one becomes the
    /// home directory. In ripgrep 16.0.0 only a leading one that ends the path or stands before a separator does.
    /// </param>
    /// <param name="repositoryConfiguration">The repository's own configuration file, for eza, which reads it first; null for none.</param>
    public static string? Locate(
        IIgnoreFileSystem fileSystem,
        string workingDirectory,
        string? homeDirectory,
        string? xdgConfigHome,
        string? gitConfigGlobal = null,
        string? gitConfigSystem = null,
        GlobRules rules = GlobRules.BeforeRipgrep16,
        string? repositoryConfiguration = null)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(workingDirectory);

        string? home = NullWhenEmpty(homeDirectory);
        string? configuration = NullWhenEmpty(xdgConfigHome) ?? Within(home, ".config");
        (string? Path, Func<string, byte[]?> Read)[] configurationFiles =
        [
            (repositoryConfiguration, fileSystem.ReadFile),
            (NullWhenEmpty(gitConfigGlobal), fileSystem.ReadNamedFile),
            (Within(home, ".gitconfig"), fileSystem.ReadFile),
            (Within(configuration, "git/config"), fileSystem.ReadFile),
            string.IsNullOrEmpty(gitConfigSystem) ? (DefaultSystemConfiguration, fileSystem.ReadFile) : (gitConfigSystem, fileSystem.ReadNamedFile),
        ];

        string? path = configurationFiles.Select(ReadSetting).FirstOrDefault(setting => setting is not null) ?? Within(configuration, "git/ignore");
        return path is null ? null : Path.Combine(workingDirectory, path);

        string? ReadSetting((string? Path, Func<string, byte[]?> Read) configurationFile) =>
            configurationFile.Path is string file && ReadOrNull(configurationFile.Read, Path.Combine(workingDirectory, file)) is byte[] content
                ? ExpandHome(FindExcludesFile(content), home, rules)
                : null;
    }

    private static string? NullWhenEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    private static string? Within(string? directory, string relativePath) =>
        directory is null ? null : Path.Join(directory, relativePath);

    private static byte[]? ReadOrNull(Func<string, byte[]?> read, string path)
    {
        try
        {
            return read(path);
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

    private static string? ExpandHome(string? path, string? home, GlobRules rules)
    {
        if (path is null || home is null)
        {
            return path;
        }

        return rules == GlobRules.Ripgrep16 ? ExpandLeadingTilde(path, home) : path.Replace("~", home, StringComparison.Ordinal);
    }

    private static string ExpandLeadingTilde(string path, string home)
    {
        bool isHome = path == "~"
            || path.StartsWith("~/", StringComparison.Ordinal)
            || path.StartsWith("~" + Path.DirectorySeparatorChar, StringComparison.Ordinal);
        return isHome ? home + path[1..] : path;
    }
}
