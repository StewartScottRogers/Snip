namespace Snip.Gdu.Options;

/// <summary>
/// What gdu's config file loading needs from the machine: the home directory, the system config
/// file's path, whether a file exists and a file's text. The edge supplies the real one; tests a fake.
/// </summary>
public interface IGduConfigFileSystem
{
    /// <summary>
    /// The system config file read before the user's (<c>/etc/gdu.yaml</c>), or null where gdu
    /// reads none (Windows).
    /// </summary>
    string? SystemConfigPath { get; }

    /// <summary>
    /// Go's <c>os.UserHomeDir</c>: returns the home directory, or null with Go's error text in
    /// <paramref name="error"/> (<c>$HOME is not defined</c>).
    /// </summary>
    /// <param name="error">Go's error text when there is no home directory.</param>
    string? HomeDirectory(out string? error);

    /// <summary>Whether a file exists at <paramref name="path"/> (Go's <c>os.Stat</c> succeeding).</summary>
    /// <param name="path">The path to test.</param>
    bool FileExists(string path);

    /// <summary>Reads the whole text of the file at <paramref name="path"/> (Go's <c>os.ReadFile</c>).</summary>
    /// <param name="path">The path to read.</param>
    GduConfigFileRead ReadFile(string path);
}
