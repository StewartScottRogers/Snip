using Snip.Bat;
using Snip.Command.Abstractions;
using Snip.Csvkit;
using Snip.Diff;
using Snip.Duff;
using Snip.Eza;
using Snip.Fd;
using Snip.Fzf;
using Snip.Gdu;
using Snip.Jq;
using Snip.Miller;
using Snip.Ripgrep;

namespace Snip.Composition;

/// <summary>
/// Every Snip command. One line per command, so tasks that each add a command merge side by side
/// (merge=union, Tasks/SharedListFiles.txt).
/// </summary>
public static class CommandCatalogue
{
    private const string Limit = "This tool only reads: it never writes a file or starts a program";

    // Ends the limit with the options that ask for what is refused, for the caller's benefit only: the gate reads no options.
    private static readonly Dictionary<string, string> RefusedOptions = new(StringComparer.Ordinal)
    {
        ["csv"] = ", so in2csv --write-sheets is refused",
        ["data"] = ", so output redirects and pipes, the tee and split verbs, system and exec are refused",
        ["disk"] = ", so -o and -l with a file, --write-config, --db without -r, and --interactive are refused",
        ["find"] = ", so -x and -X are refused",
        ["fuzzy"] = ", so --history and bindings that run a command are refused",
        ["search"] = ", so --pre, -z and --hostname-bin are refused",
        ["view"] = ", so --paging=always, --generate-config-file and cache --clear are refused",
    };

    /// <summary>
    /// Gets every command, in the order <c>snip --help</c> lists them. Each is made, and its port's library loaded, only when
    /// more than its name is asked of it (ADR-0522).
    /// </summary>
    public static IReadOnlyList<ISnipCommand> All { get; } =
    [
        new DeferredSnipCommand("view", () => new BatCommand()),
        new DeferredSnipCommand("csv", () => new CsvkitCommand()),
        new DeferredSnipCommand("duplicates", () => new DuffCommand()),
        new DeferredSnipCommand("list", () => new EzaCommand()),
        new DeferredSnipCommand("find", () => new FdCommand()),
        new DeferredSnipCommand("fuzzy", () => new FzfCommand()),
        new DeferredSnipCommand("disk", () => new GduCommand()),
        new DeferredSnipCommand("json", () => new JqCommand()),
        new DeferredSnipCommand("data", () => new MillerCommand()),
        new DeferredSnipCommand("search", () => new RipgrepCommand()),
        new DeferredSnipCommand("diff", () => new DiffCommand()),
    ];

    /// <summary>
    /// Gets every command for a host whose caller is not the user, such as the MCP server: none writes a file, starts a
    /// program or opens the terminal, and each one's summary says so (ADR-0213). <c>snip csv</c>'s csvsql and sql2csv also
    /// refuse, in SQLite's words, to create or change a database file (ADR-0183).
    /// </summary>
    public static IReadOnlyList<ISnipCommand> AllWithoutSideEffects { get; } =
        [.. All.Select(command => new SideEffectRefusingCommand(command.Name == "csv" ? CsvkitWithReadOnlyDatabaseFiles() : command, Limit + RefusedOptions.GetValueOrDefault(command.Name)))];

    private static DeferredSnipCommand CsvkitWithReadOnlyDatabaseFiles() => new("csv", () => CsvkitCommand.WithReadOnlyDatabaseFiles());
}
