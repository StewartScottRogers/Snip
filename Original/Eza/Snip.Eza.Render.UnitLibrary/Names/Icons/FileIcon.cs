using Snip.Eza.Metadata;

namespace Snip.Eza.Render.Names.Icons;

/// <summary>Chooses the Nerd Font icon <c>--icons</c> prints before a name.</summary>
/// <remarks>
/// Measured on eza 0.23.5: a directory gets its name's icon (exact letter case), else U+F115 when it is empty and U+E5FF
/// when it is not; anything else gets its whole name's icon (exact letter case), else its extension's (the text after the
/// last dot, any letter case: <c>x.tar.gz</c> is <c>gz</c>, <c>.hidden</c> is <c>hidden</c>), else U+F15B when the name has a
/// dot and U+F086F when it has none. A symbolic link gets its target's kind's icon; a broken one is treated as a file.
/// </remarks>
public static class FileIcon
{
    /// <summary>The icon of a non-empty directory with no icon of its own.</summary>
    public const string Directory = "\uE5FF";

    /// <summary>The icon of an empty directory with no icon of its own.</summary>
    public const string EmptyDirectory = "\uF115";

    /// <summary>The icon of a file whose name has a dot but no icon of its own.</summary>
    public const string File = "\uF15B";

    /// <summary>The icon of a file whose name has no dot and no icon of its own.</summary>
    public const string FileWithoutExtension = "\U000F086F";

    /// <summary>Returns an entry's icon.</summary>
    /// <param name="kind">The entry's kind; for a symbolic link, its target's (a broken link passes <see cref="EntryKind.Symlink"/>).</param>
    /// <param name="fileName">The entry's name, without its directory.</param>
    /// <param name="isEmptyDirectory">Whether a directory has no entries.</param>
    /// <returns>The icon, one character or a surrogate pair.</returns>
    public static string For(EntryKind kind, string fileName, bool isEmptyDirectory)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return kind == EntryKind.Directory ? ForDirectory(fileName, isEmptyDirectory) : ForFile(fileName);
    }

    private static string ForDirectory(string fileName, bool isEmptyDirectory)
    {
        if (IconsByDirectoryName.Icons.TryGetValue(fileName, out string? directoryIcon))
        {
            return directoryIcon;
        }

        return isEmptyDirectory ? EmptyDirectory : Directory;
    }

    private static string ForFile(string fileName)
    {
        if (IconsByFileName.Icons.TryGetValue(fileName, out string? nameIcon))
        {
            return nameIcon;
        }

        int dot = fileName.LastIndexOf('.');
        if (dot < 0)
        {
            return FileWithoutExtension;
        }

        return IconsByExtension.Icons.TryGetValue(fileName[(dot + 1)..], out string? extensionIcon) ? extensionIcon : File;
    }
}
