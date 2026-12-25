using Snip.ProgramStart;

namespace Snip.Bat.Wildcards;

/// <summary>What bat makes of its command line on Windows, where the shells pass wildcards on: it takes every argument from the crate wild 2.2.1
/// (src/argsiter.rs, MIT), which puts the names of what a pattern matches in its place (ADR-0433).</summary>
internal static class BatWindowsArguments
{
    /// <summary>Makes the arguments bat works with.</summary>
    /// <param name="count">How many arguments the process got after <c>snip view</c>.</param>
    /// <param name="commandLine">The command line of the process, which still has the quotes.</param>
    /// <param name="files">The disk.</param>
    /// <returns>The arguments. A pattern that matches nothing stays as it is.</returns>
    public static IReadOnlyList<string> Of(int count, string commandLine, IWildcardFiles files)
    {
        WindowsCommandLineReader reader = new(WindowsCommandLine.LastArguments(commandLine, count));
        List<string> arguments = [];
        while (reader.Next() is CommandLineArgument argument)
        {
            int before = arguments.Count;
            bool optionsHaveEnded = arguments.Contains("--");
            if (argument.Pattern is string pattern)
            {
                arguments.AddRange(WildcardSearch.Find(pattern, files).Select((path, index) => AsFile(path, optionsHaveEnded, before + index == 0)));
            }

            if (arguments.Count == before)
            {
                arguments.Add(argument.Text);
            }
        }

        return arguments;
    }

    // Unlike bat, which takes a file named --pager=x for the option, - for standard input and cache for the subcommand.
    private static string AsFile(string path, bool optionsHaveEnded, bool isFirst)
    {
        bool isRead = path == "-" || (path.StartsWith('-') && !optionsHaveEnded) || (path == "cache" && isFirst);
        return isRead ? @".\" + path : path;
    }
}
