namespace Snip.Gdu.Scanner;

/// <summary>The one-character flags gdu marks an item with.</summary>
public static class DiskItemFlag
{
    /// <summary>Nothing to mark.</summary>
    public const char None = ' ';

    /// <summary>A directory that could not be read.</summary>
    public const char ReadError = '!';

    /// <summary>A directory with an unreadable directory somewhere below it.</summary>
    public const char ErrorBelow = '.';

    /// <summary>A symbolic link or another file that is not regular.</summary>
    public const char NotRegular = '@';

    /// <summary>A file with more than one hard link, counted once.</summary>
    public const char HardLink = 'H';

    /// <summary>A directory that was read and held no entries at all, counted before any filter, as gdu 6.0.0 marks it.</summary>
    public const char Empty = 'e';

    /// <summary>A browsed zip or jar file, and every directory in one.</summary>
    public const char Zip = 'Z';

    /// <summary>A browsed tar file, and every directory in one.</summary>
    public const char Tar = 'T';
}
