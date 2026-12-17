namespace Snip.Fd.Filters;

/// <summary>What kind of file-system entry a <see cref="FilterEntry"/> describes.</summary>
public enum EntryKind
{
    /// <summary>A regular file.</summary>
    File,

    /// <summary>A directory.</summary>
    Directory,

    /// <summary>A symbolic link that is not followed.</summary>
    Symlink,

    /// <summary>A block device.</summary>
    BlockDevice,

    /// <summary>A character device.</summary>
    CharDevice,

    /// <summary>A Unix domain socket.</summary>
    Socket,

    /// <summary>A named pipe (FIFO).</summary>
    Pipe,

    /// <summary>Anything else; fd's <c>-t</c> never matches it.</summary>
    Other,
}
