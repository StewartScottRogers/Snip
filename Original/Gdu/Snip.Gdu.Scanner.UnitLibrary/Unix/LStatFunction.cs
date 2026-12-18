namespace Snip.Gdu.Scanner.Unix;

/// <summary>Which C library function reads an entry's status without following a symbolic link.</summary>
internal enum LStatFunction
{
    /// <summary>glibc's <c>lstat</c> in <c>libc.so.6</c>, exported from glibc 2.33 on.</summary>
    LinuxLStat,

    /// <summary>glibc's <c>__lxstat</c> with version 1, the only name before glibc 2.33 on x86-64.</summary>
    LinuxLegacyLStatVersion1,

    /// <summary>glibc's <c>__lxstat</c> with version 0, the only name before glibc 2.33 on 64-bit Arm.</summary>
    LinuxLegacyLStatVersion0,

    /// <summary>macOS's <c>lstat</c> on Apple silicon, where it already fills the 64-bit inode layout.</summary>
    MacLStat,

    /// <summary>macOS's <c>lstat$INODE64</c> on Intel, where plain <c>lstat</c> fills the old 32-bit inode layout.</summary>
    MacLStatInode64,
}
