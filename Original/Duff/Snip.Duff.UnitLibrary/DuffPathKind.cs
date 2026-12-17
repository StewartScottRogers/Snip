namespace Snip.Duff;

/// <summary>The file type duff 0.5.2's <c>process_path</c> switches on (<c>st_mode &amp; S_IFMT</c>).</summary>
public enum DuffPathKind
{
    /// <summary>A regular file.</summary>
    Regular,

    /// <summary>A directory.</summary>
    Directory,

    /// <summary>A symbolic link, as <c>lstat</c> sees it.</summary>
    SymbolicLink,

    /// <summary>A named pipe.</summary>
    NamedPipe,

    /// <summary>A block device.</summary>
    BlockDevice,

    /// <summary>A character device.</summary>
    CharacterDevice,

    /// <summary>A socket.</summary>
    Socket,

    /// <summary>Any other type, which duff reports as "This cannot happen".</summary>
    Unknown,
}
