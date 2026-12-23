namespace Snip.Gdu;

/// <summary>A file on a disk with no space left: every write fails.</summary>
internal sealed class FullDiskStream : MemoryStream
{
    public override void Write(ReadOnlySpan<byte> buffer) => throw new IOException("disk full");
}
