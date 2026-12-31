using Snip.Command.Abstractions;

namespace Snip.Cli;

/// <summary>
/// Writes <c>snip --ai-help</c>: Markdown help an AI agent can act on. With no category it lists
/// the categories (one per command, plus <c>exit-codes</c> and <c>output</c>); <c>all</c> prints
/// every section; a category name prints that one. Each command's own text comes from its
/// <see cref="ISnipCommand.AiHelp"/>, so a port never edits Snip.Cli. When that text opens with the
/// command's own <c>## snip &lt;name&gt;</c> heading, that heading is the section's only one.
/// </summary>
public static class AiHelpWriter
{
    /// <summary>The category that prints every section.</summary>
    public const string AllCategory = "all";

    /// <summary>The category that describes Snip's own exit codes.</summary>
    public const string ExitCodesCategory = "exit-codes";

    /// <summary>The category that says what each command writes for a program that reads its output.</summary>
    public const string OutputCategory = "output";

    /// <summary>Writes the help for the arguments that follow <c>--ai-help</c>.</summary>
    /// <param name="commands">Every available command.</param>
    /// <param name="arguments">The arguments after <c>--ai-help</c>: none, or one category.</param>
    /// <param name="output">Standard output, for the help.</param>
    /// <param name="error">Standard error, for a category not understood.</param>
    /// <returns><see cref="SnipExitCodes.Success"/>, or <see cref="SnipExitCodes.UsageError"/> for an unknown category.</returns>
    public static int Write(IReadOnlyList<ISnipCommand> commands, IReadOnlyList<string> arguments, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        if (arguments.Count == 0)
        {
            WriteCategories(commands, output);
            return SnipExitCodes.Success;
        }

        string category = arguments[0];
        if (arguments.Count > 1 || !WriteCategory(commands, category, output))
        {
            error.WriteLine($"snip: unknown --ai-help category '{string.Join(' ', arguments)}'. Run 'snip --ai-help' for the list of categories.");
            return SnipExitCodes.UsageError;
        }

        return SnipExitCodes.Success;
    }

    private static bool WriteCategory(IReadOnlyList<ISnipCommand> commands, string category, TextWriter output)
    {
        switch (category)
        {
            case AllCategory:
                WriteEverySection(commands, output);
                return true;
            case ExitCodesCategory:
                WriteExitCodes(output);
                return true;
            case OutputCategory:
                WriteOutputForms(output);
                return true;
        }

        ISnipCommand? command = commands.FirstOrDefault(candidate => candidate.Name == category);
        if (command is null)
        {
            return false;
        }

        WriteCommand(command, output);
        return true;
    }

    private static void WriteCategories(IReadOnlyList<ISnipCommand> commands, TextWriter output)
    {
        output.WriteLine("# snip --ai-help");
        output.WriteLine();
        output.WriteLine("Snip is one command line for files and data. Each subcommand takes its upstream's own options and produces its upstream's output and exit codes. Snip never touches the network.");
        output.WriteLine();
        output.WriteLine("## Categories");
        output.WriteLine();
        foreach (ISnipCommand command in commands)
        {
            string description = CommandLoading.DescribeOr(() => $"{command.Summary} (from {command.Upstream.Name}, {PortedStatus(command)})");
            output.WriteLine($"- `{command.Name}`: `snip {command.Name}`, {description}");
        }

        output.WriteLine($"- `{ExitCodesCategory}`: the exit codes snip itself returns");
        output.WriteLine($"- `{OutputCategory}`: what each command writes for a program that reads it");
        output.WriteLine();
        output.WriteLine($"Run `snip --ai-help <category>` for one category, or `snip --ai-help {AllCategory}` for every one.");
    }

    private static void WriteEverySection(IReadOnlyList<ISnipCommand> commands, TextWriter output)
    {
        output.WriteLine("# snip --ai-help all");
        foreach (ISnipCommand command in commands)
        {
            output.WriteLine();
            WriteCommand(command, output);
        }

        output.WriteLine();
        WriteExitCodes(output);
        output.WriteLine();
        WriteOutputForms(output);
    }

    // The section is made whole before it is written, so a command that cannot be loaded leaves no half of one.
    private static void WriteCommand(ISnipCommand command, TextWriter output)
    {
        string newLine = output.NewLine;
        output.Write(CommandLoading.DescribeOr(
            () => ComposeSection(command, newLine),
            $"## snip {command.Name}{newLine}{newLine}This command {CommandLoading.CannotBeLoaded}.{newLine}"));
    }

    private static string ComposeSection(ISnipCommand command, string newLine)
    {
        using StringWriter section = new() { NewLine = newLine };
        WriteSection(command, section);
        return section.ToString();
    }

    private static void WriteSection(ISnipCommand command, TextWriter output)
    {
        (string heading, string help) = SeparateHeading(command);
        output.WriteLine(heading);
        output.WriteLine();
        output.WriteLine(command.Summary);
        output.WriteLine();
        output.WriteLine($"- Upstream: {command.Upstream.Name} ({command.Upstream.Repository})");
        output.WriteLine($"- Status: {PortedStatus(command)}");
        if (!command.IsPorted)
        {
            output.WriteLine($"- `snip {command.Name}` exits {SnipExitCodes.UsageError} with a message on standard error until it is ported.");
        }

        if (help.Length > 0)
        {
            output.WriteLine();
            output.WriteLine(help);
        }
    }

    // A command's own heading names the upstream version, so it replaces the plain one (ADR-0208).
    private static (string Heading, string Help) SeparateHeading(ISnipCommand command)
    {
        string plainHeading = $"## snip {command.Name}";
        string help = command.AiHelp.TrimEnd();
        string firstLine = help.Split('\n', 2)[0];
        string heading = firstLine.TrimEnd();
        return $"{heading} ".StartsWith($"{plainHeading} ", StringComparison.Ordinal)
            ? (heading, help[firstLine.Length..].TrimStart('\r', '\n'))
            : (plainHeading, help);
    }

    private static void WriteExitCodes(TextWriter output)
    {
        output.WriteLine("## Exit codes");
        output.WriteLine();
        output.WriteLine("A ported command returns its upstream's own exit codes. Snip itself returns:");
        output.WriteLine();
        output.WriteLine($"- `{SnipExitCodes.Success}`: success (`--help`, `--version`, `--ai-help`).");
        output.WriteLine($"- `{SnipExitCodes.UsageError}`: the command line was not understood (an unknown command or `--ai-help` category), or the command is not yet ported. A message goes to standard error.");
    }

    private static void WriteOutputForms(TextWriter output)
    {
        output.WriteLine("""
            ## Output

            Standard output carries results only; standard error carries diagnostics only. Snip has no option of its own for the
            form of the output: each command has its upstream's options. For a program that reads the output:

            - `snip search --json TODO src`: one JSON message per line.
            - `snip disk -o- src`: gdu's JSON export of the directory `src`.
            - `snip csv csvjson data.csv`: a CSV file as a JSON array; `snip csv csvjson --stream data.csv`: one JSON object
              per line; `snip csv csvstat --json data.csv`: a CSV file's statistics as JSON.
            - `snip json -c . data.json`: each JSON value on one line.
            - `snip data --icsv --ojson cat data.csv`: records as JSON; `snip data --icsv --ojsonl cat data.csv`: one JSON object per line.
            - Text whose names or lines end in NUL, so that a line break in one does no harm: `snip find -0`,
              `snip search -l -0 TODO src`, `snip fuzzy -f TODO --print0`, `snip duplicates -0 -e` (which also reads its names so),
              `snip json --raw-output0 .name data.json`.

            `snip list`, `snip view` and `snip diff` write text only.
            """.ReplaceLineEndings(output.NewLine));
    }

    private static string PortedStatus(ISnipCommand command) => command.IsPorted ? "ported" : "not yet ported";
}
