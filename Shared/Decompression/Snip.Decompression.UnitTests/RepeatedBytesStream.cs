namespace Snip.Decompression.UnitTests;

/// <summary>Reads as the same bytes over and over, without holding more than one copy.</summary>
internal sealed class RepeatedBytesStream(byte[] bytes, int copies) : MemoryStream(bytes)
{
    private int copiesLeft = copies - 1;

    /// <summary>Also reads into spans, which <see cref="MemoryStream"/> sends here in a derived class.</summary>
    public override int Read(byte[] buffer, int offset, int count)
    {
        if (Position == Length && copiesLeft > 0)
        {
            copiesLeft--;
            Position = 0;
        }

        return base.Read(buffer, offset, count);
    }
}
