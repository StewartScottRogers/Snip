using Snip.Bat;
using Snip.Command.Abstractions;
using Snip.Csvkit;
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
    /// <summary>Gets every command, in the order <c>snip --help</c> lists them.</summary>
    public static IReadOnlyList<ISnipCommand> All { get; } =
    [
        new BatCommand(),
        new CsvkitCommand(),
        new DuffCommand(),
        new EzaCommand(),
        new FdCommand(),
        new FzfCommand(),
        new GduCommand(),
        new JqCommand(),
        new MillerCommand(),
        new RipgrepCommand(),
    ];

    /// <summary>
    /// Gets every command for a host whose caller is not the user, such as the MCP server: <c>snip csv</c> reads database
    /// files but never creates or changes one (ADR-0183). Every other command is the one in <see cref="All"/>.
    /// </summary>
    public static IReadOnlyList<ISnipCommand> AllWithReadOnlyDatabaseFiles { get; } =
        [.. All.Select(command => command is CsvkitCommand ? CsvkitCommand.WithReadOnlyDatabaseFiles() : command)];
}
