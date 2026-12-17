namespace Snip.Fd.Options;

/// <summary>The entry types fd's <c>--type</c> option selects.</summary>
public enum FdFileType
{
    /// <summary>Regular files: <c>file</c> or <c>f</c>.</summary>
    File,

    /// <summary>Directories: <c>directory</c>, <c>dir</c> or <c>d</c>.</summary>
    Directory,

    /// <summary>Symbolic links: <c>symlink</c> or <c>l</c>.</summary>
    Symlink,

    /// <summary>Block devices: <c>block-device</c> or <c>b</c>.</summary>
    BlockDevice,

    /// <summary>Character devices: <c>char-device</c> or <c>c</c>.</summary>
    CharDevice,

    /// <summary>Executable files: <c>executable</c> or <c>x</c>.</summary>
    Executable,

    /// <summary>Empty files or directories: <c>empty</c> or <c>e</c>.</summary>
    Empty,

    /// <summary>Sockets: <c>socket</c> or <c>s</c>.</summary>
    Socket,

    /// <summary>Named pipes: <c>pipe</c> or <c>p</c>.</summary>
    Pipe,
}
