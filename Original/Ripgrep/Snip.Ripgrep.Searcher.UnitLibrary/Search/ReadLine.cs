namespace Snip.Ripgrep.Searcher.Search;

/// <summary>One line <see cref="LineReader"/> read.</summary>
/// <param name="Bytes">The line's bytes with its terminator, if it had one.</param>
/// <param name="ByteOffset">The offset of the line's first byte.</param>
internal sealed record ReadLine(byte[] Bytes, long ByteOffset)
{
    /// <summary>The offset after the line's last byte.</summary>
    internal long End => ByteOffset + Bytes.Length;
}
