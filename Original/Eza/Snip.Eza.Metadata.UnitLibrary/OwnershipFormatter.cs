using System.Globalization;

namespace Snip.Eza.Metadata;

/// <summary>Writes eza's links (<c>-H</c>), inode (<c>-i</c>), user and group (<c>-g</c>, numeric with <c>-n</c>) columns.</summary>
public static class OwnershipFormatter
{
    /// <summary>Writes the hard link count, or <c>-</c> when the platform gives none.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>Such as <c>2</c>.</returns>
    public static string FormatLinks(EntryMetadata entry) => Number(entry.LinkCount);

    /// <summary>Writes the inode number, or <c>-</c> when the platform gives none.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>Such as <c>19</c>.</returns>
    public static string FormatInode(EntryMetadata entry) =>
        entry.Inode is ulong inode ? inode.ToString(CultureInfo.InvariantCulture) : "-";

    /// <summary>Writes the owning user: its name, or its ID when numeric or nameless; <c>-</c> when the platform gives none.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="numeric">Whether <c>-n</c> asks for the ID.</param>
    /// <returns>Such as <c>stewart</c> or <c>1000</c>.</returns>
    public static string FormatUser(EntryMetadata entry, bool numeric) => Owner(entry.UserId, entry.UserName, numeric);

    /// <summary>Writes the owning group: its name, or its ID when numeric or nameless; <c>-</c> when the platform gives none.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="numeric">Whether <c>-n</c> asks for the ID.</param>
    /// <param name="smart">
    /// Whether <c>--smart-group</c> asks for <c>:</c> in place of a group named as the user is. Measured on eza 0.23.5: names are
    /// compared even under <c>-n</c>, and equal IDs without names stay as they are.
    /// </param>
    /// <returns>Such as <c>staff</c>, <c>1000</c> or <c>:</c>.</returns>
    public static string FormatGroup(EntryMetadata entry, bool numeric, bool smart = false) =>
        smart && entry.GroupName is not null && entry.GroupName == entry.UserName ? ":" : Owner(entry.GroupId, entry.GroupName, numeric);

    private static string Owner(long? id, string? name, bool numeric) =>
        numeric || name is null ? Number(id) : name;

    private static string Number(long? value) =>
        value is long number ? number.ToString(CultureInfo.InvariantCulture) : "-";
}
