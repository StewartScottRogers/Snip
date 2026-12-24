using Snip.Fd.Output;

namespace Snip.Fd;

/// <summary>What the result colours need to know about an entry that is no link.</summary>
/// <param name="Kind">What kind of entry it is.</param>
/// <param name="Mode">Its Unix permission bits, set-user-ID, set-group-ID and sticky included.</param>
internal readonly record struct FdFileStatus(FdFileKind Kind, int Mode);
