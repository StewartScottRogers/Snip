namespace Snip.Bat.Options;

/// <summary>Parses bat 0.27.0's arguments, BAT_OPTS, the BAT_* variables and its config files into <see cref="BatOptions"/>, with clap's exact errors.</summary>
public static class BatOptionsParser
{
    /// <summary>The bytes bat writes when the config file or BAT_OPTS has an unclosed quote (exit code 1).</summary>
    public const string ConfigParseError = "\u001b[31m[bat error]\u001b[0m: Could not parse configuration file\n";

    /// <summary>Parses bat's arguments: the command line alone first, whose error or --version wins as in bat, then the config files or BAT_OPTS, the BAT_* variables and the command line together.</summary>
    /// <param name="programName">The executable's name as clap prints it on usage lines (bat.exe on Windows).</param>
    /// <param name="commandLine">The command-line arguments, without the program name.</param>
    /// <param name="readVariable">Reads an environment variable, or null when it is not set.</param>
    /// <param name="configFiles">Where the config files are, and how to read them.</param>
    /// <param name="hasCacheSubcommand">Whether a first argument <c>cache</c> is the subcommand. bat has none where the working directory
    /// has a file or folder of that name, and then takes <c>cache</c> for a FILE like any other.</param>
    /// <returns>The options, the cache subcommand's options, or the error bat reports.</returns>
    public static BatOptionsParseResult Parse(
        string programName,
        IReadOnlyList<string> commandLine,
        Func<string, string?> readVariable,
        BatConfigFiles configFiles,
        bool hasCacheSubcommand = true)
    {
        ArgumentNullException.ThrowIfNull(programName);
        ArgumentNullException.ThrowIfNull(commandLine);
        ArgumentNullException.ThrowIfNull(readVariable);
        ArgumentNullException.ThrowIfNull(configFiles);
        try
        {
            return hasCacheSubcommand && commandLine.Count > 0 && commandLine[0] == "cache"
                ? BatOptionsParseResult.ForCache(BatOptionsBuilder.BuildCacheOptions(BatCommandLineParser.Parse(BatArgumentTables.Cache, [.. commandLine.Skip(1)], programName)))
                : ParseMain(programName, commandLine, readVariable, configFiles);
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
        BatConfigFiles configFiles)
    {
        // bat checks its command line alone before it reads BAT_OPTS, the config files or the BAT_*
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
            () => configFiles.ReadLines(readVariable));
        if (arguments is null)
        {
            return BatOptionsParseResult.ForError(ConfigParseError, 1);
        }

        BatOptions typed = BatOptionsBuilder.BuildOptions(commandLineAlone);
        BatOptions options = BatOptionsBuilder.BuildOptions(BatCommandLineParser.Parse(BatArgumentTables.Main, arguments, programName));
        options.NumbersFromCommandLine = typed.Number || typed.NumberNonblank;
        return BatOptionsParseResult.ForOptions(options);
    }
}
