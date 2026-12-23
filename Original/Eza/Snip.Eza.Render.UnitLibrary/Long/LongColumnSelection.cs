using Snip.Eza.Metadata;

namespace Snip.Eza.Render.Long;

/// <summary>Turns a <see cref="LongColumnChoice"/> into the columns eza 0.23.5 prints, in its order.</summary>
public static class LongColumnSelection
{
    private static readonly (LongColumn Column, Func<LongColumnChoice, bool> Chosen, bool OnWindows)[] Order =
    [
        (LongColumn.Inode, choice => choice.Inode, false),
        (LongColumn.Octal, choice => choice.Octal, false),
        (LongColumn.Permissions, choice => choice.Permissions, true),
        (LongColumn.Links, choice => choice.Links, false),
        (LongColumn.Size, choice => choice.Size, true),
        (LongColumn.Language, choice => choice.Language, true),
        (LongColumn.CodeLines, choice => choice.CodeLines, true),
        (LongColumn.CodePercent, choice => choice.CodePercent, true),
        (LongColumn.Blocks, choice => choice.Blocks, false),
        (LongColumn.User, choice => choice.User, false),
        (LongColumn.Group, choice => choice.Group, false),
        (LongColumn.Flags, choice => choice.Flags, true),
        (LongColumn.SecurityContext, choice => choice.SecurityContext, false),
        (LongColumn.Modified, choice => choice.Times.Contains(TimeField.Modified), true),
        (LongColumn.Changed, choice => choice.Times.Contains(TimeField.Changed), true),
        (LongColumn.Created, choice => choice.Times.Contains(TimeField.Created), true),
        (LongColumn.Accessed, choice => choice.Times.Contains(TimeField.Accessed), true),
        (LongColumn.Git, choice => choice.Git, true),
        (LongColumn.GitRepo, choice => choice.GitRepo, true),
    ];

    /// <summary>
    /// The chosen columns in eza's order. On Windows eza 0.23.5 prints no inode, octal, links,
    /// blocks, user, group or security context column even when asked (measured), so those are left out.
    /// </summary>
    /// <param name="choice">The columns the command line asks for.</param>
    /// <param name="windows">Whether the listing is on Windows.</param>
    /// <returns>The columns to print, before the file name.</returns>
    public static IReadOnlyList<LongColumn> Select(LongColumnChoice choice, bool windows)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return [.. Order.Where(entry => entry.Chosen(choice) && (entry.OnWindows || !windows)).Select(entry => entry.Column)];
    }
}
