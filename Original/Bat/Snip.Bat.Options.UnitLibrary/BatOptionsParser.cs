namespace Snip.Bat.Options;

/// <summary>Parses bat 0.27.0's arguments, BAT_OPTS, the BAT_* variables and its config file into <see cref="BatOptions"/>, with clap's exact errors.</summary>
public static class BatOptionsParser
{
    /// <summary>The bytes bat writes when the config file or BAT_OPTS has an unclosed quote (exit code 1).</summary>
    public const string ConfigParseError = "\u001b[31m[bat error]\u001b[0m: Could not parse configuration file\n";

    /// <summary>Parses bat's arguments: the command line alone first, whose error or --version wins as in bat, then the config file or BAT_OPTS, the BAT_* variables and the command line together.</summary>
    /// <param name="programName">The executable's name as clap prints it on usage lines (bat.exe on Windows).</param>
    /// <param name="commandLine">The command-line arguments, without the program name.</param>
    /// <param name="readVariable">Reads an environment variable, or null when it is not set.</param>
    /// <param name="readTextFile">Reads a text file, or null when it does not exist.</param>
    /// <param name="defaultConfigDirectory">bat's default config directory on this platform.</param>
    /// <returns>The options, the cache subcommand's options, or the error bat reports.</returns>
    public static BatOptionsParseResult Parse(
        string programName,
        IReadOnlyList<string> commandLine,
        Func<string, string?> readVariable,
        Func<string, string?> readTextFile,
        string defaultConfigDirectory)
    {
        ArgumentNullException.ThrowIfNull(programName);
        ArgumentNullException.ThrowIfNull(commandLine);
        ArgumentNullException.ThrowIfNull(readVariable);
        ArgumentNullException.ThrowIfNull(readTextFile);
        ArgumentNullException.ThrowIfNull(defaultConfigDirectory);
        try
        {
            return commandLine.Count > 0 && commandLine[0] == "cache"
                ? BatOptionsParseResult.ForCache(BatOptionsBuilder.BuildCacheOptions(BatCommandLineParser.Parse(BatArgumentTables.Cache, [.. commandLine.Skip(1)], programName)))
                : ParseMain(programName, commandLine, readVariable, readTextFile, defaultConfigDirectory);
        }
        catch (BatCommandLineException error)
        {
            return BatOptionsParseResult.ForError(error.Message, 2);
        }
    }

    private static BatOptionsParseResult ParseMain(
        string programName,
        IReadOnlyList<string> commandLine,
        Func<string, string?> readVariable,
        Func<string, string?> readTextFile,
        string defaultConfigDirectory)
    {
        // bat checks its command line alone before it reads BAT_OPTS, the config file or the BAT_*
        // variables, so an error there is reported with a usage line that holds none of them.
        // --version there ends the run before any of them is read.
        BatArgumentMatches commandLineAlone = BatCommandLineParser.Parse(BatArgumentTables.Main, commandLine, programName);
        if (commandLineAlone.ParseEnded)
        {
            return BatOptionsParseResult.ForOptions(BatOptionsBuilder.BuildOptions(commandLineAlone));
        }

        List<string>? arguments = BatArgumentSources.Combine(
            commandLine,
            readVariable,
            () => readTextFile(BatArgumentSources.ConfigFilePath(readVariable, defaultConfigDirectory)));
        return arguments is null
            ? BatOptionsParseResult.ForError(ConfigParseError, 1)
            : BatOptionsParseResult.ForOptions(BatOptionsBuilder.BuildOptions(BatCommandLineParser.Parse(BatArgumentTables.Main, arguments, programName)));
    }
}
