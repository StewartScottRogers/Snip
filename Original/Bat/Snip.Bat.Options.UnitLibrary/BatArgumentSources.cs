namespace Snip.Bat.Options;

/// <summary>Puts together the arguments bat parses: the config file (or BAT_OPTS in its place), then the BAT_* variables, then the command line, so later ones win.</summary>
internal static class BatArgumentSources
{
    private static readonly (string Option, string Variable)[] VariableOptions =
    [
        ("--tabs", "BAT_TABS"),
        ("--theme", "BAT_THEME"),
        ("--theme-dark", "BAT_THEME_DARK"),
        ("--theme-light", "BAT_THEME_LIGHT"),
        ("--pager", "BAT_PAGER"),
        ("--paging", "BAT_PAGING"),
        ("--style", "BAT_STYLE"),
        ("--terminal-width", "BAT_WIDTH"),
    ];

    /// <summary>Puts the arguments together.</summary>
    /// <param name="commandLine">The command-line arguments, without the program name.</param>
    /// <param name="readVariable">Reads an environment variable, or null when it is not set.</param>
    /// <param name="readConfigFile">Reads the config file, or null when there is none.</param>
    /// <returns>The arguments, or null when the config file or BAT_OPTS cannot be split into words.</returns>
    public static List<string>? Combine(IReadOnlyList<string> commandLine, Func<string, string?> readVariable, Func<string?> readConfigFile)
    {
        if (commandLine.Count > 0 && commandLine[0] == "cache")
        {
            return [.. commandLine];
        }

        List<string> arguments = [];
        if (!TryAddConfigArguments(commandLine, readVariable, readConfigFile, arguments))
        {
            return null;
        }

        AddVariables(readVariable, arguments);
        arguments.AddRange(commandLine);
        return arguments;
    }

    private static bool TryAddConfigArguments(IReadOnlyList<string> commandLine, Func<string, string?> readVariable, Func<string?> readConfigFile, List<string> arguments) =>
        commandLine.Contains("--no-config") || TryAddLines(readVariable("BAT_OPTS") ?? readConfigFile() ?? string.Empty, arguments);

    private static void AddVariables(Func<string, string?> readVariable, List<string> arguments)
    {
        foreach ((string option, string variable) in VariableOptions)
        {
            if (readVariable(variable) is string value)
            {
                arguments.Add(option);
                arguments.Add(value);
            }
        }
    }

    /// <summary>Finds bat's config file: BAT_CONFIG_PATH, else "config" in BAT_CONFIG_DIR, else in the default directory.</summary>
    /// <param name="readVariable">Reads an environment variable, or null when it is not set.</param>
    /// <param name="defaultConfigDirectory">bat's default config directory on this platform.</param>
    /// <returns>The config file's path.</returns>
    public static string ConfigFilePath(Func<string, string?> readVariable, string defaultConfigDirectory) =>
        readVariable("BAT_CONFIG_PATH") ?? Path.Combine(readVariable("BAT_CONFIG_DIR") ?? defaultConfigDirectory, "config");

    private static bool TryAddLines(string content, List<string> arguments)
    {
        foreach (string line in content.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0 && line[0] != '#'))
        {
            if (!BatShellWords.TrySplit(line, out List<string> words))
            {
                return false;
            }

            arguments.AddRange(words);
        }

        return true;
    }
}
