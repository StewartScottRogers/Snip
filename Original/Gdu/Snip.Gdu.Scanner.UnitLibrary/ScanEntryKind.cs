namespace Snip.Gdu.Scanner;

/// <summary>What kind of file-system entry a <see cref="ScanEntry"/> describes.</summary>
public enum ScanEntryKind
{
    /// <summary>A regular file.</summary>
    RegularFile,

    /// <summary>A directory.</summary>
    Directory,

    /// <summary>A symbolic link, not followed.</summary>
    SymbolicLink,

    /// <summary>Anything else that is not a regular file (a device, socket or pipe).</summary>
    Other,
}
