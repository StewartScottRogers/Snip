namespace Snip.Gdu;

/// <summary>
/// One of gdu's cobra commands with its flags and subcommands, both sorted by name as cobra visits
/// them: read from the command's own help, so each description is written once.
/// </summary>
/// <param name="Name">The command's name, as cobra's messages give it.</param>
/// <param name="Flags">Its flags.</param>
/// <param name="Subcommands">The subcommands its help lists, each with its short description.</param>
internal sealed record GduCobraCommand(
    string Name,
    IReadOnlyList<GduCobraFlag> Flags,
    IReadOnlyList<(string Name, string Description)> Subcommands)
{
    private const int FlagNameColumn = 6;

    // The three defaults pflag appends to a usage text in gdu's help; "(default is ...)" is gdu's own text.
    private static readonly string[] AppendedDefaults =
        [" (default [/proc,/dev,/sys,/run])", " (default \"/dev/null\")", " (default true)"];

    /// <summary>Returns the command <paramref name="target"/> runs.</summary>
    /// <param name="target">The command found on a command line.</param>
    /// <param name="processorCount">The machine's processor count, which a flag's description names.</param>
    public static GduCobraCommand For(GduCommandTarget target, int processorCount) => target.Kind switch
    {
        GduCommandKind.Root => FromHelp("gdu", GduHelpTexts.Root(processorCount)),
        GduCommandKind.Help => FromHelp("help", GduHelpTexts.Help),
        GduCommandKind.Completion => FromHelp("completion", GduHelpTexts.Completion),
        GduCommandKind.CompletionShell => FromHelp(target.Shell!, GduHelpTexts.Shell(target.Shell!)),
        _ => new GduCobraCommand("__complete", [new GduCobraFlag("help", "h", string.Empty, "help for __complete")], []),
    };

    /// <summary>Returns the flag cobra finds for <paramref name="name"/>: one letter is a shorthand only, even after <c>--</c>.</summary>
    /// <param name="name">The name as typed, without dashes.</param>
    public GduCobraFlag? FindFlag(string name) =>
        Flags.FirstOrDefault(flag => (name.Length == 1 ? flag.Shorthand : flag.Name) == name);

    private static GduCobraCommand FromHelp(string name, string help) =>
        new(name, [.. Section(help, "Flags:").Select(ReadFlag)], [.. Section(help, "Available Commands:").Select(ReadSubcommand)]);

    // A section is its heading and the lines up to the next empty one or the end.
    private static IEnumerable<string> Section(string help, string heading) =>
        help.Split('\n').SkipWhile(line => line != heading).Skip(1).TakeWhile(line => line.Length > 0);

    // "  -t, --top int      Show only ..." or "      --depth int      Show ...".
    private static GduCobraFlag ReadFlag(string line)
    {
        (string nameAndType, string usage) = SplitColumns(line[FlagNameColumn..]);
        string[] words = nameAndType.Split(' ');
        string shorthand = line[..FlagNameColumn].Trim(' ', '-', ',');
        return new GduCobraFlag(words[0][2..], shorthand, words.Length > 1 ? words[1] : string.Empty, WithoutAppendedDefault(usage));
    }

    private static (string Name, string Description) ReadSubcommand(string line) => SplitColumns(line.TrimStart());

    private static (string Left, string Right) SplitColumns(string line)
    {
        int gap = line.IndexOf("  ", StringComparison.Ordinal);
        return (line[..gap], line[gap..].TrimStart());
    }

    private static string WithoutAppendedDefault(string usage)
    {
        string appended = AppendedDefaults.FirstOrDefault(text => usage.EndsWith(text, StringComparison.Ordinal), string.Empty);
        return usage[..^appended.Length];
    }
}
