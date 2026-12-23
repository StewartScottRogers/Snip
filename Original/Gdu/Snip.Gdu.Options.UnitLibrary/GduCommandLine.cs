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
        GduOptions configured = new GduConfigLoader(files).Load(arguments, out IReadOnlyList<string> messages);
        GduOptions? options = GduFlagParser.Parse(arguments, configured, out string? error);
        return new GduCommandLineResult(options, error, messages);
    }

    /// <summary>Parses gdu's command line <paramref name="arguments"/> for the flags it sets, reading no config file.</summary>
    /// <param name="arguments">The arguments after the program name.</param>
    public static GduParsedFlags ParseSetFlags(IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        return GduFlagParser.ParseSetFlags(arguments);
    }
}
