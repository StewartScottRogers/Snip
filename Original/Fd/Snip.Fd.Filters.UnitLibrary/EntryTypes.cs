namespace Snip.Fd.Filters;

/// <summary>The entry types fd's <c>-t</c> option names; several may be given.</summary>
[Flags]
public enum EntryTypes
{
    /// <summary>No type named.</summary>
    None = 0,

    /// <summary><c>f</c>, <c>file</c>: regular files.</summary>
    File = 1,

    /// <summary><c>d</c>, <c>directory</c>: directories.</summary>
    Directory = 2,

    /// <summary><c>l</c>, <c>symlink</c>: symbolic links.</summary>
    Symlink = 4,

    /// <summary><c>b</c>, <c>block-device</c>: block devices.</summary>
    BlockDevice = 8,

    /// <summary><c>c</c>, <c>char-device</c>: character devices.</summary>
    CharDevice = 16,

    /// <summary><c>x</c>, <c>executable</c>: executable files only.</summary>
    Executable = 32,

    /// <summary><c>e</c>, <c>empty</c>: empty files and directories only.</summary>
    Empty = 64,

    /// <summary><c>s</c>, <c>socket</c>: sockets.</summary>
    Socket = 128,

    /// <summary><c>p</c>, <c>pipe</c>: named pipes.</summary>
    Pipe = 256,
}
