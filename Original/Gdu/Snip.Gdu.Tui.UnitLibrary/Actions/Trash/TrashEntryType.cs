namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>The kinds of entry a move across file systems tells apart.</summary>
internal enum TrashEntryType
{
    /// <summary>A directory.</summary>
    Directory,

    /// <summary>A regular file.</summary>
    File,

    /// <summary>A symbolic link.</summary>
    Link,

    /// <summary>A named pipe, socket or device, which is not copied.</summary>
    Special,
}
