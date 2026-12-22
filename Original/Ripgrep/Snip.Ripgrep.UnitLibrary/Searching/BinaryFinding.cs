namespace Snip.Ripgrep.Searching;

/// <summary>The first NUL byte of a file.</summary>
/// <param name="Offset">Its offset in the bytes searched.</param>
/// <param name="StoppedSearch">Whether it ended the search, as in a file a walk found; otherwise the search went on.</param>
internal sealed record BinaryFinding(long Offset, bool StoppedSearch);
