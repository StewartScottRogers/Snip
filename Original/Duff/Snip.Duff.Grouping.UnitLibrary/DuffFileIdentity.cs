namespace Snip.Duff.Grouping;

/// <summary>The device and inode a file entry lives on, as <c>stat</c> reports them.</summary>
/// <param name="Device">The device number (<c>st_dev</c>).</param>
/// <param name="Inode">The inode number (<c>st_ino</c>).</param>
public readonly record struct DuffFileIdentity(ulong Device, ulong Inode);
