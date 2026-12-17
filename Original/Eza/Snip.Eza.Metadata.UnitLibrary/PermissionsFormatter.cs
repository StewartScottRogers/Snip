using System.Globalization;

namespace Snip.Eza.Metadata;

/// <summary>
/// Writes eza's permissions (<c>.rw-r--r--</c> on Unix, the attributes <c>-a---</c> on Windows), octal
/// permissions (<c>-o</c>) and flags (<c>-O</c>) columns, as measured from eza 0.23.5.
/// </summary>
public static class PermissionsFormatter
{
    /// <summary>Writes Unix permissions: the kind character, then user, group and other triplets.</summary>
    /// <param name="kind">The entry's kind.</param>
    /// <param name="mode">The permission bits.</param>
    /// <returns>Ten characters, such as <c>.rw-r--r--</c>, <c>drwxrwxrwt</c> or <c>.rwsr-xr-x</c>.</returns>
    public static string FormatUnix(EntryKind kind, UnixFileMode mode) =>
        string.Concat(
            UnixKindCharacter(kind).ToString(),
            Triplet(mode, UnixFileMode.UserRead, UnixFileMode.UserWrite, UnixFileMode.UserExecute, UnixFileMode.SetUser, 's'),
            Triplet(mode, UnixFileMode.GroupRead, UnixFileMode.GroupWrite, UnixFileMode.GroupExecute, UnixFileMode.SetGroup, 's'),
            Triplet(mode, UnixFileMode.OtherRead, UnixFileMode.OtherWrite, UnixFileMode.OtherExecute, UnixFileMode.StickyBit, 't'));

    /// <summary>Writes octal permissions: four octal digits with the special bits first, such as <c>0644</c> or <c>4755</c>.</summary>
    /// <param name="mode">The permission bits.</param>
    /// <returns>The four digits.</returns>
    public static string FormatOctal(UnixFileMode mode) =>
        Convert.ToString((int)mode & 0xFFF, 8).PadLeft(4, '0');

    /// <summary>Writes Windows attributes: <c>d</c>, <c>l</c> or <c>-</c>, then archive, read-only, hidden and system.</summary>
    /// <param name="kind">The entry's kind.</param>
    /// <param name="attributes">The file attributes.</param>
    /// <returns>Five characters, such as <c>-a---</c>, <c>d----</c> or <c>-arhs</c>.</returns>
    public static string FormatAttributes(EntryKind kind, FileAttributes attributes) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{WindowsKindCharacter(kind)}{Flag(attributes, FileAttributes.Archive, 'a')}{Flag(attributes, FileAttributes.ReadOnly, 'r')}{Flag(attributes, FileAttributes.Hidden, 'h')}{Flag(attributes, FileAttributes.System, 's')}");

    /// <summary>Writes the flags column from Windows attributes: the names joined by hyphens, or <c>-</c> when none is set.</summary>
    /// <param name="attributes">The file attributes.</param>
    /// <returns>Such as <c>archive</c>, <c>readonly-hidden-system-archive</c> or <c>-</c>.</returns>
    public static string FormatWindowsFlags(FileAttributes attributes)
    {
        (FileAttributes Attribute, string Name)[] named =
        [
            (FileAttributes.ReadOnly, "readonly"),
            (FileAttributes.Hidden, "hidden"),
            (FileAttributes.System, "system"),
            (FileAttributes.Archive, "archive"),
        ];
        string[] set = [.. named.Where(flag => attributes.HasFlag(flag.Attribute)).Select(flag => flag.Name)];
        return set.Length == 0 ? "-" : string.Join('-', set);
    }

    private static char UnixKindCharacter(EntryKind kind) => kind switch
    {
        EntryKind.Directory => 'd',
        EntryKind.Symlink => 'l',
        EntryKind.Pipe => '|',
        EntryKind.Socket => 's',
        EntryKind.CharacterDevice => 'c',
        EntryKind.BlockDevice => 'b',
        _ => '.',
    };

    private static char WindowsKindCharacter(EntryKind kind) => kind switch
    {
        EntryKind.Directory => 'd',
        EntryKind.Symlink => 'l',
        _ => '-',
    };

    private static char Flag(FileAttributes attributes, FileAttributes attribute, char letter) =>
        attributes.HasFlag(attribute) ? letter : '-';

    private static string Triplet(UnixFileMode mode, UnixFileMode read, UnixFileMode write, UnixFileMode execute, UnixFileMode special, char specialLetter)
    {
        char r = mode.HasFlag(read) ? 'r' : '-';
        char w = mode.HasFlag(write) ? 'w' : '-';
        return string.Concat(r.ToString(), w.ToString(), ExecuteCharacter(mode.HasFlag(execute), mode.HasFlag(special), specialLetter).ToString());
    }

    private static char ExecuteCharacter(bool execute, bool special, char specialLetter) => (execute, special) switch
    {
        (true, true) => specialLetter,
        (false, true) => char.ToUpperInvariant(specialLetter),
        (true, false) => 'x',
        _ => '-',
    };
}
