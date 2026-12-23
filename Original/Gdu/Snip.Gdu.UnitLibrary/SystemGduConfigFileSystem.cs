using Snip.Gdu.Options;

namespace Snip.Gdu;

/// <summary>
/// The real machine behind gdu's config file loading: <c>/etc/gdu.yaml</c> off Windows, the home
/// directory from <c>USERPROFILE</c> on Windows and <c>HOME</c> elsewhere (Go's <c>os.UserHomeDir</c>),
/// and files read from disk with Go's error texts.
/// </summary>
/// <param name="windows">Whether the machine is Windows.</param>
/// <param name="readEnvironmentVariable">Reads an environment variable, null when unset.</param>
/// <param name="readAllText">Reads a whole file (<see cref="File.ReadAllText(string)"/> on the real disk).</param>
internal sealed class SystemGduConfigFileSystem(bool windows, Func<string, string?> readEnvironmentVariable, Func<string, string> readAllText) : IGduConfigFileSystem
{
    /// <inheritdoc/>
    public string? SystemConfigPath => windows ? null : "/etc/gdu.yaml";

    /// <inheritdoc/>
    public string? HomeDirectory(out string? error)
    {
        string? home = readEnvironmentVariable(windows ? "USERPROFILE" : "HOME");
        if (string.IsNullOrEmpty(home))
        {
            error = windows ? "%userprofile% is not defined" : "$HOME is not defined";
            return null;
        }

        error = null;
        return home;
    }

    /// <inheritdoc/>
    public bool FileExists(string path) => File.Exists(path) || Directory.Exists(path);

    /// <inheritdoc/>
    public GduConfigFileRead ReadFile(string path)
    {
        if (Directory.Exists(path))
        {
            return GduConfigFileRead.Failed($"read {path}: {(windows ? "Incorrect function." : "is a directory")}", false);
        }

        try
        {
            return GduConfigFileRead.Read(readAllText(path));
        }
        catch (Exception failure) when (GduOutputFile.IsFileFailure(failure) || failure is ArgumentException)
        {
            // .NET refuses an empty path before it looks for the file.
            return OpenFailure(path, failure is ArgumentException ? new FileNotFoundException() : failure);
        }
    }

    private GduConfigFileRead OpenFailure(string path, Exception failure) => GduConfigFileRead.Failed(
        Scanner.Filters.IgnoreFileLines.OpenFailure(path, failure, windows),
        failure is FileNotFoundException or DirectoryNotFoundException);
}
