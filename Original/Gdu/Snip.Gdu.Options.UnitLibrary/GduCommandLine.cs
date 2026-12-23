namespace Snip.Gdu.Options;

/// <summary>
/// gdu 6.0.0's start-up: the config files first, then the command line, which overrides them.
/// </summary>
public static class GduCommandLine
{
    /// <summary>Parses gdu's command line <paramref name="arguments"/> over its config files.</summary>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="files">The file system and home directory the config files are read through.</param>
    public static GduCommandLineResult Parse(IReadOnlyList<string> arguments, IGduConfigFileSystem files)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(files);
        GduConfigLoad config = new GduConfigLoader(files).Load(arguments);
        GduOptions? options = GduFlagParser.Parse(arguments, config.Options, out string? error);
        return new GduCommandLineResult(options, error, config);
    }

    /// <summary>Parses gdu's command line <paramref name="arguments"/> for the flags it sets, reading no config file.</summary>
    /// <param name="arguments">The arguments after the program name.</param>
    public static GduParsedFlags ParseSetFlags(IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        return GduFlagParser.ParseSetFlags(arguments);
    }

    /// <summary>
    /// gdu's <c>setDefaultConfigFilePath</c>: <c>~/.config/gdu/gdu.yaml</c> when it exists, else <c>~/.gdu.yaml</c>;
    /// empty when there is no home directory.
    /// </summary>
    /// <param name="files">The file system and home directory.</param>
    /// <param name="error">Go's error text when there is no home directory, else null.</param>
    public static string FindDefaultConfigFile(IGduConfigFileSystem files, out string? error)
    {
        ArgumentNullException.ThrowIfNull(files);
        string? home = files.HomeDirectory(out error);
        if (home is null)
        {
            error ??= "";
            return "";
        }

        error = null;
        string configured = Path.Join(home, ".config", "gdu", "gdu.yaml");
        return files.FileExists(configured) ? configured : Path.Join(home, ".gdu.yaml");
    }
}
