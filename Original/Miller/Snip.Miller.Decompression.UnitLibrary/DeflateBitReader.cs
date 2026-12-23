using Snip.Decompression;

namespace Snip.Miller.Decompression;

/// <summary>
/// Reads deflate data bit by bit, the lowest bit of each byte first. It reads a byte only when a bit of it is needed, as Go's
/// <c>compress/flate</c> does, so the input stands right after the data when the data ends.
/// </summary>
/// <param name="input">The compressed data.</param>
internal sealed class DeflateBitReader(CompressedInput input)
{
    private readonly long start = input.Position;
    private uint bits;
    private int count;

    /// <summary>Reads a number of up to 16 bits.</summary>
    /// <param name="width">How many bits.</param>
    /// <returns>The number.</returns>
    /// <exception cref="CompressedDataException">The data has ended.</exception>
    public int ReadBits(int width)
    {
        this.Fill(width);
        int value = (int)(this.bits & ((1u << width) - 1));
        this.Drop(width);
        return value;
    }

    /// <summary>Reads one symbol.</summary>
    /// <param name="codes">The codes it is written in.</param>
    /// <returns>The symbol.</returns>
    /// <exception cref="CompressedDataException">The data has ended.</exception>
    /// <exception cref="IOException">The next bits are no code.</exception>
    public int ReadSymbol(DeflateCodeTable codes)
    {
        int length = codes.BitsToStartWith;
        uint entry;
        do
        {
            this.Fill(length);
            entry = codes.Find(this.bits);
            length = DeflateCodeTable.LengthOf(entry);
        }
        while (length > this.count);

        if (length == 0)
        {
            throw this.Corrupt();
        }

        this.Drop(length);
        return DeflateCodeTable.SymbolOf(entry);
    }

    /// <summary>Drops the rest of the byte being read, before an uncompressed block.</summary>
    public void DropPartialByte()
    {
        this.bits = 0;
        this.count = 0;
    }

    /// <summary>Words damaged data as Go does.</summary>
    /// <returns>The error, which names how many bytes of the deflate data have been read.</returns>
    public IOException Corrupt() => new($"flate: corrupt input before offset {input.Position - this.start}");

    private void Fill(int width)
    {
        while (this.count < width)
        {
            this.bits |= (uint)input.ReadByte() << this.count;
            this.count += 8;
        }
    }

    private void Drop(int width)
    {
        this.bits >>= width;
        this.count -= width;
    }
}
