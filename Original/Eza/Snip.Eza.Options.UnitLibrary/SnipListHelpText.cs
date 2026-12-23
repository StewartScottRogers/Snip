using System.Text;

namespace Snip.Eza.Options;

/// <summary>
/// The text <c>snip list --help</c> prints: Snip's own words about what <c>snip list</c> does, never eza's (ADR-0275).
/// Names, value names and possible values come from <see cref="EzaOptionTable"/>; the headings and descriptions stand here.
/// </summary>
public static class SnipListHelpText
{
    private const int DescriptionColumn = 36;

    private const string Opening =
        "snip list - show what directories hold, and facts about each entry\n\n"
        + "Usage: snip list [OPTIONS] [FILE]...\n\n"
        + "A directory given as FILE has its contents listed, anything else is listed itself. With no FILE,\n"
        + "snip list shows the current directory, or reads the names to list from standard input when that is\n"
        + "not a terminal.\n\n"
        + "An option shown with [<VALUE>] can stand alone, but takes a word after it as its value: write\n"
        + "--icons=auto src, not --icons src. The value auto means only on a terminal.\n";

    private const string Closing =
        "\nExit codes: 0 when all went well; 2 for a bad command line or a FILE that is not there; 3 for -T with -aa,\n"
        + "for options refused because EZA_STRICT is set, or for a bad value in an environment variable.\n";

    private static readonly Section[] Sections =
    [
        new("Views", null,
        [
            new("grid", "Fit the names into columns, filled from the top down (the default)\nWith -l, set the rows side by side"),
            new("across", "Fill the grid from left to right instead"),
            new("oneline", "Put every name on its own line"),
            new("long", "Give every entry a row of facts: permissions, size, date and more"),
            new("tree", "Draw each FILE with everything below it as a tree"),
            new("recurse", "Go on to list every directory below, each under its path"),
            new("level", "Limit how deep -T and -R go"),
            new("follow-symlinks", "Let -T and -R enter directories through symbolic links"),
            new("width", "Fit the grid to this many columns, whatever the terminal's width"),
            new("code", "Count lines of code and print a table by language, not a listing\nShows line counts, percentages or, by default, both"),
        ]),
        new("Which entries", null,
        [
            new("all", "Include hidden entries; give it twice for . and .. as well"),
            new("almost-all", "Include hidden entries, as a single -a does"),
            new("treat-dirs-as-files", "Show a directory given as FILE itself, not what it holds"),
            new("only-dirs", "Keep directories only"),
            new("only-files", "Keep files only"),
            new("show-symlinks", "With -D or -f, also keep the symbolic links that lead to such entries"),
            new("no-symlinks", "Drop symbolic links"),
            new("ignore-glob", "Drop names that match a glob; put | between several"),
            new("git-ignore", "Drop what git ignores in the repository of a FILE"),
            new("stdin", "Read names from standard input, one per line, when no FILE is given"),
        ]),
        new("Order", null,
        [
            new("sort", "Sort by this field instead of name\nName and .Name tell capitals from small letters, .name and .Name skip a\nleading dot, date puts the oldest first and age the newest"),
            new("reverse", "Sort the other way round; directories stay where the next two put them"),
            new("group-directories-first", "Put directories ahead of the rest"),
            new("group-directories-last", "Put directories after the rest"),
        ]),
        new("Names and colours", null,
        [
            new("classify", "End a name with a sign of its kind: / directory, @ symbolic link,\n* executable, | pipe, = socket"),
            new("icons", "Put an icon before every name"),
            new("hyperlink", "Turn every name into a link that a terminal can open"),
            new("absolute", "Print the full path as the name; follow resolves symbolic links too\nAlone it means on"),
            new("no-quotes", "Leave names with spaces or quotes in them unquoted"),
            new("short-nix", "Cut the hash in a Nix store name to eight characters"),
            new("dereference", "Describe a symbolic link by the facts of its target"),
            new("color", "Use colours; the NO_COLOR variable turns auto off"),
            new("color-scale", "Colour sizes, dates (age) or both by their place in the listing's range\nPut commas between several; alone it means all"),
            new("color-scale-mode", "Colour that scale in shades (gradient, the default) or in set colours"),
        ]),
        new("Columns of the long view (-l)", "Windows has none for inode, octal permissions, links, blocks, user, group or security context.",
        [
            new("header", "Start with a row of column titles"),
            new("binary", "Write sizes in multiples of 1024 (Ki, Mi) rather than 1000 (k, M)"),
            new("bytes", "Write sizes as whole numbers of bytes"),
            new("total-size", "Count everything inside a directory as its size (not on Windows)"),
            new("blocksize", "Add the space an entry takes up on the disk"),
            new("octal-permissions", "Add the permissions as an octal number"),
            new("inode", "Add the inode number"),
            new("links", "Add the number of hard links"),
            new("group", "Add the owning group"),
            new("smart-group", "With -g, write : for a group named like the entry's user"),
            new("numeric", "Write users and groups as their numbers"),
            new("flags", "Add Windows' readonly, hidden, system and archive flags; - elsewhere"),
            new("context", "Add a security context column; snip reads no contexts and prints ?"),
            new("loc", "Add each file's language with its lines of code, its percentage of the\nlisting's code or, by default, both"),
            new("extended", "List extended attributes under their entry, with -T too (not on Windows)"),
            new("mounts", "Name the file system mounted on an entry, with -T too (not on Windows)"),
            new("no-permissions", "Drop the permissions"),
            new("no-filesize", "Drop the size"),
            new("no-user", "Drop the user"),
        ]),
        new("Dates in the long view (-l)", "-m, -u, -U and --changed can be combined to show several dates.",
        [
            new("time", "Show this date only; without any of these options it is modified"),
            new("modified", "Show when the contents last changed"),
            new("changed", "Show when the contents or the metadata last changed"),
            new("accessed", "Show when the entry was last read"),
            new("created", "Show when the entry was made"),
            new("time-style", "Write dates as default, iso, long-iso, full-iso or relative, or in a\nformat of your own after a plus sign, such as +%Y-%m-%d"),
            new("no-time", "Drop the dates"),
        ]),
        new("Git in the long view (-l)", null,
        [
            new("git", "Add each entry's status, two characters: staged, then not staged"),
            new("git-repos", "Add the state (| clean, + changed) and branch of each repository"),
            new("git-repos-no-status", "Add the branch of each repository without its state"),
            new("no-git", "Drop the git columns, even those asked for"),
        ]),
        new("About snip list", null,
        [
            new("help", "Print this text"),
            new("version", "Print the version"),
        ]),
    ];

    /// <summary>Returns the help text.</summary>
    /// <param name="windowsRules">True for the values the options take on Windows, false for those on Linux and macOS.</param>
    /// <returns>The text, each line ending in a line feed.</returns>
    public static string For(bool windowsRules)
    {
        EzaOptionTable table = EzaOptionTable.For(windowsRules);
        StringBuilder text = new(Opening);
        foreach (Section section in Sections)
        {
            text.Append('\n').Append(section.Heading).Append(":\n");
            if (section.Remark is not null)
            {
                text.Append("  ").Append(section.Remark).Append('\n');
            }

            foreach (Entry entry in section.Entries)
            {
                AppendOption(text, table.FindLong(entry.Option)!, entry.Description);
            }
        }

        return text.Append(Closing).ToString();
    }

    private static void AppendOption(StringBuilder text, EzaOptionSpec spec, string description)
    {
        string names = (spec.Short is char shortName ? $"  -{shortName}, " : "      ") + spec.Display;
        string values = spec.ShownValues.Count == 0 ? string.Empty : $"\nValues: {string.Join(", ", spec.ShownValues)}";
        string indented = (description + values).Replace("\n", "\n" + new string(' ', DescriptionColumn), StringComparison.Ordinal);
        text.Append(names.PadRight(DescriptionColumn)).Append(indented).Append('\n');
    }

    private sealed record Section(string Heading, string? Remark, Entry[] Entries);

    private sealed record Entry(string Option, string Description);
}
