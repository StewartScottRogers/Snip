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
}
