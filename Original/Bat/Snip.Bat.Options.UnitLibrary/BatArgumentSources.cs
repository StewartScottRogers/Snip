namespace Snip.Bat.Options;

/// <summary>Puts together the arguments bat parses for its main command (bat cache reads none of these): the config files (or BAT_OPTS in their place), then the BAT_* variables, then the command line, so later ones win.</summary>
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
    /// <param name="readConfigLines">Reads the lines of the config files.</param>
    /// <returns>The arguments, or null when the config files or BAT_OPTS cannot be split into words.</returns>
    public static List<string>? Combine(IReadOnlyList<string> commandLine, Func<string, string?> readVariable, Func<string> readConfigLines)
    {
        List<string> arguments = [];
        if (!TryAddConfigArguments(commandLine, readVariable, readConfigLines, arguments))
        {
            return null;
        }

        AddVariables(readVariable, arguments);
        arguments.AddRange(commandLine);
        return arguments;
    }

    private static bool TryAddConfigArguments(IReadOnlyList<string> commandLine, Func<string, string?> readVariable, Func<string> readConfigLines, List<string> arguments) =>
        commandLine.Contains("--no-config") || TryAddLines(readVariable("BAT_OPTS") ?? readConfigLines(), arguments);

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
