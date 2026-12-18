namespace Snip.Bat;

/// <summary>bat's default config and cache directories (src/bin/bat/directories.rs through the etcetera crate):
/// the known folders on Windows, the XDG base directories elsewhere, each with <c>bat</c> appended.</summary>
internal static class BatDirectories
{
    /// <summary>bat's config directory when <c>BAT_CONFIG_DIR</c> is not set.</summary>
    /// <param name="windows">Whether this is Windows.</param>
    /// <param name="readVariable">Reads an environment variable.</param>
    /// <param name="folder">Reads a Windows known folder.</param>
    /// <returns><c>%APPDATA%\bat</c> on Windows, else <c>$XDG_CONFIG_HOME/bat</c> or <c>~/.config/bat</c>.</returns>
    public static string DefaultConfigDirectory(bool windows, Func<string, string?> readVariable, Func<Environment.SpecialFolder, string> folder) =>
        Path.Combine(
            windows ? folder(Environment.SpecialFolder.ApplicationData) : XdgDirectory(readVariable, "XDG_CONFIG_HOME", ".config"),
            "bat");

    /// <summary>bat's cache directory when <c>BAT_CACHE_PATH</c> is not set.</summary>
    /// <param name="windows">Whether this is Windows.</param>
    /// <param name="readVariable">Reads an environment variable.</param>
    /// <param name="folder">Reads a Windows known folder.</param>
    /// <returns><c>%LOCALAPPDATA%\bat</c> on Windows, else <c>$XDG_CACHE_HOME/bat</c> or <c>~/.cache/bat</c>.</returns>
    public static string DefaultCacheDirectory(bool windows, Func<string, string?> readVariable, Func<Environment.SpecialFolder, string> folder) =>
        Path.Combine(
            windows ? folder(Environment.SpecialFolder.LocalApplicationData) : XdgDirectory(readVariable, "XDG_CACHE_HOME", ".cache"),
            "bat");

    // etcetera's Xdg strategy takes the variable only when it holds an absolute path, else the folder in the home directory.
    private static string XdgDirectory(Func<string, string?> readVariable, string variable, string homeFolder)
    {
        string? value = readVariable(variable);
        return value is not null && value.StartsWith('/') ? value : Path.Combine(readVariable("HOME") ?? string.Empty, homeFolder);
    }
}
