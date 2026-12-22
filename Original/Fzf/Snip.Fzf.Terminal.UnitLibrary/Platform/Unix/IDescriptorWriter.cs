namespace Snip.Fzf.Terminal.Platform.Unix;

/// <summary>Writes to an open file descriptor.</summary>
internal interface IDescriptorWriter
{
    /// <summary>Writes as many of the bytes as the descriptor takes now.</summary>
    /// <param name="bytes">The bytes, at least one.</param>
    /// <returns>How many it took; 0 to try again.</returns>
    /// <exception cref="IOException">The descriptor cannot be written to.</exception>
    int Write(ReadOnlySpan<byte> bytes);
}
