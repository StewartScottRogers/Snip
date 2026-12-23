using Snip.Eza.Metadata;

namespace Snip.Eza.Render.Long;

/// <summary>
/// The long-view columns a command line asks for, as plain switches: each <c>--no-*</c> option
/// clears its default-on switch, and each column option sets its switch.
/// </summary>
public sealed record LongColumnChoice
{
    /// <summary><c>-i</c>/<c>--inode</c>.</summary>
    public bool Inode { get; init; }

    /// <summary><c>-o</c>/<c>--octal-permissions</c>.</summary>
    public bool Octal { get; init; }

    /// <summary>The permissions column; <c>--no-permissions</c> clears it.</summary>
    public bool Permissions { get; init; } = true;

    /// <summary><c>-H</c>/<c>--links</c>.</summary>
    public bool Links { get; init; }

    /// <summary>The size column; <c>--no-filesize</c> clears it.</summary>
    public bool Size { get; init; } = true;

    /// <summary><c>--loc</c>, in every mode.</summary>
    public bool Language { get; init; }

    /// <summary><c>--loc=lines</c> or <c>--loc=both</c>.</summary>
    public bool CodeLines { get; init; }

    /// <summary><c>--loc=percent</c> or <c>--loc=both</c>.</summary>
    public bool CodePercent { get; init; }

    /// <summary><c>-S</c>/<c>--blocksize</c>.</summary>
    public bool Blocks { get; init; }

    /// <summary>The user column; <c>--no-user</c> clears it.</summary>
    public bool User { get; init; } = true;

    /// <summary><c>-g</c>/<c>--group</c>.</summary>
    public bool Group { get; init; }

    /// <summary><c>-O</c>/<c>--flags</c>.</summary>
    public bool Flags { get; init; }

    /// <summary><c>-Z</c>/<c>--context</c>.</summary>
    public bool SecurityContext { get; init; }

    /// <summary>
    /// The dates to show: the modified time by default, the one <c>-t</c>/<c>--time</c> names, or
    /// those <c>-m</c>, <c>--changed</c>, <c>-U</c> and <c>-u</c> add; empty under <c>--no-time</c>.
    /// </summary>
    public IReadOnlyCollection<TimeField> Times { get; init; } = [TimeField.Modified];

    /// <summary><c>--git</c>, when the listing is inside a repository (and not <c>--no-git</c>).</summary>
    public bool Git { get; init; }

    /// <summary><c>--git-repos</c> or <c>--git-repos-no-status</c>.</summary>
    public bool GitRepo { get; init; }
}
