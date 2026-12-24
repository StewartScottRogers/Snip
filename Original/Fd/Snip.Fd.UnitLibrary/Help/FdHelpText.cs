namespace Snip.Fd.Help;

/// <summary>Lays out fd 10.5.2's help as clap does: the description, the usage line, the arguments and the options.</summary>
/// <param name="programName">The program name the usage line shows.</param>
/// <param name="isLong">Whether to give <c>--help</c>, not <c>-h</c>.</param>
/// <param name="unix">Whether to list the options only fd built for Linux and macOS has.</param>
/// <param name="width">The columns to wrap at.</param>
/// <param name="coloured">Whether to print headings and names bold.</param>
internal sealed class FdHelpText(string programName, bool isLong, bool unix, int width, bool coloured)
{
    private const int OwnLineIndent = 10;
    private const int ValueIndent = 12;
    private const string Bold = "\u001b[1m";
    private const string Underline = "\u001b[4m";
    private const string Reset = "\u001b[0m";

    /// <summary>Lays out the whole text.</summary>
    /// <returns>The text, ending in a line feed.</returns>
    public string Render()
    {
        string description = isLong ? FdHelpContent.LongDescription : FdHelpContent.ShortDescription;
        string ending = isLong ? "\n\n" + FdHelpWrapping.Wrap(FdHelpContent.LongEnding, width, 0) : string.Empty;
        return FdHelpWrapping.Wrap(description, width, 0)
            + $"\n\n{Heading("Usage:")} {Name(programName)} [OPTIONS] [pattern] [path]..."
            + $"\n\n{Section("Arguments:", FdHelpContent.Positionals)}"
            + $"\n\n{Section("Options:", FdHelpContent.Options)}{ending}\n";
    }

    private string Section(string heading, IReadOnlyList<FdHelpArgument> arguments)
    {
        FdHelpArgument[] listed = [.. arguments.Where(argument => (isLong || argument.Summary is not null) && (unix || !argument.IsUnixOnly))];
        int column = listed.Max(argument => Label(argument, name => name).Length) + 2;

        // clap also asks whether a text is too long for what is left of the line; in both sections of fd's help one always is.
        bool onOwnLines = isLong || (width >= column && column * 5 > width * 2);
        IEnumerable<string> entries = listed.Select(argument => onOwnLines
            ? $"{Label(argument, Name)}\n{new string(' ', OwnLineIndent)}{Text(argument, OwnLineIndent)}"
            : $"{Label(argument, Name)}{new string(' ', column - Label(argument, name => name).Length)}{Text(argument, column)}");
        return $"{Heading(heading)}\n{string.Join(isLong ? "\n\n" : "\n", entries)}";
    }

    private static string Label(FdHelpArgument argument, Func<string, string> showName) => argument switch
    {
        { Short: "", Long: "" } => $"  {argument.Value}",
        { Short: "" } => $"      {showName(argument.Long)}{argument.Value}",
        { Long: "" } => $"  {showName(argument.Short)}",
        _ => $"  {showName(argument.Short)}, {showName(argument.Long)}{argument.Value}",
    };

    private string Text(FdHelpArgument argument, int indent)
    {
        string text = isLong ? argument.Description : argument.Summary + ShortValues(argument);
        string wrapped = FdHelpWrapping.Wrap(text, width - indent, indent);
        return isLong ? wrapped + LongValues(argument) : wrapped;
    }

    private static string ShortValues(FdHelpArgument argument) => argument.PossibleValues.Count == 0
        ? string.Empty
        : $" [default: {argument.Default}] [possible values: {string.Join(", ", argument.PossibleValues.Select(value => value.Name))}]";

    private string LongValues(FdHelpArgument argument)
    {
        string indent = new(' ', OwnLineIndent);
        string values = argument.PossibleValues.Count == 0
            ? string.Empty
            : $"\n\n{indent}Possible values:{string.Concat(argument.PossibleValues.Select(value => $"\n{indent}- {PossibleValue(argument, value.Name, value.Meaning)}"))}";
        return argument.Default is null
            ? values
            : $"{values}\n{indent}\n{indent}{FdHelpWrapping.Wrap($"[default: {argument.Default}]", width - OwnLineIndent, OwnLineIndent)}";
    }

    private string PossibleValue(FdHelpArgument argument, string name, string meaning)
    {
        int longest = argument.PossibleValues.Max(value => value.Name.Length);
        int available = width > ValueIndent ? width - ValueIndent : int.MaxValue;

        // The name is a word of its own to clap, bold or not, so where only the name fits the colon starts the next line.
        string beforeColon = name.Length < available ? string.Empty : " ";
        string text = $"{name}{beforeColon}:{new string(' ', longest - name.Length + 1)}{meaning}";
        return Name(name) + FdHelpWrapping.Wrap(text, available, ValueIndent)[name.Length..];
    }

    private string Heading(string text) => coloured ? $"{Bold}{Underline}{text}{Reset}" : text;

    private string Name(string text) => coloured ? $"{Bold}{text}{Reset}" : text;
}
