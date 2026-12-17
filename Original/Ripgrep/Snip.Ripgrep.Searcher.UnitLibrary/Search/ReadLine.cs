namespace Snip.Ripgrep.Searcher.Search;

/// <summary>One thing <see cref="LineReader"/> read: a line, or (when <see cref="Line"/> is null) the first NUL byte.</summary>
/// <param name="Line">The line's bytes with its terminator, or null for a NUL byte.</param>
/// <param name="ByteOffset">The offset of the line's first byte, or of the NUL byte.</param>
internal sealed record ReadLine(byte[]? Line, long ByteOffset);
