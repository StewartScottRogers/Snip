using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Text;

/// <summary>Names a listed item as gdu's <c>printItem</c> does with <c>--show-symlink-target</c>: a symbolic link with a target as its name, <c> -> </c> and the link's text.</summary>
public static class SymlinkTargetText
{
    /// <summary>Gives the name a directory listing prints for an item.</summary>
    /// <param name="item">The listed item.</param>
    /// <param name="name">The name printed without <c>--show-symlink-target</c> (a directory's after its <c>/</c>), as the line shows it.</param>
    /// <param name="options">Whether <c>--show-symlink-target</c> is on, and how the link's name and target are shown.</param>
    /// <param name="paintLinkName">Paints the link's own name (gdu's bold cyan on a terminal; unchanged to a pipe).</param>
    /// <returns><c>name -> target</c> for a link with a target while the option is on; <paramref name="name"/> otherwise.</returns>
    public static string Format(DiskItem item, string name, TextListingOptions options, Func<string, string> paintLinkName)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(paintLinkName);
        return options.ShowSymlinkTarget && item is DiskFile { SymlinkTarget.Length: > 0 } link
            ? paintLinkName(options.Shown(link.Name)) + " -> " + options.Shown(link.SymlinkTarget)
            : name;
    }
}
