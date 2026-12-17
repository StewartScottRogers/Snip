using Snip.Duff.Grouping;

namespace Snip.Duff;

/// <summary>What duff reads from <c>lstat</c> or <c>stat</c>: the file type, the size and the device and inode.</summary>
/// <param name="Kind">The file type.</param>
/// <param name="Size">The size in bytes.</param>
/// <param name="Identity">The device and inode, or <see langword="null"/> when the file system cannot tell.</param>
public sealed record DuffPathStatus(DuffPathKind Kind, long Size, DuffFileIdentity? Identity);
