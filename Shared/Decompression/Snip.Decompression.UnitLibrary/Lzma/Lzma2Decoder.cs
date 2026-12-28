namespace Snip.Decompression.Lzma;

/// <summary>Decodes LZMA2 data: chunks of LZMA or uncompressed data up to an end marker, as liblzma 5.8.4's <c>lzma2_decoder.c</c> does.</summary>
/// <param name="input">The compressed data.</param>
/// <param name="window">The bytes that matches copy from.</param>
internal sealed class Lzma2Decoder(CompressedInput input, SlidingWindow window)
{
    private const int EndOfData = 0;
    private const int UncompressedWithWindowReset = 1;
    private const int Uncompressed = 2;
    private const int FirstLzma = 0x80;
    private const int FirstLzmaWithStateReset = 0xA0;
    private const int FirstLzmaWithProperties = 0xC0;
    private const int FirstLzmaWithWindowReset = 0xE0;

    private readonly LzmaDecoder lzma = new(window);
    private readonly LzmaRangeDecoder bits = new(input);
    private bool needsWindowReset = true;
    private bool needsProperties = true;

    /// <summary>Decodes the data at the input's position.</summary>
    /// <returns>The decompressed bytes in order, each segment valid until the next is asked for.</returns>
    internal IEnumerable<ReadOnlyMemory<byte>> Decode()
    {
        for (int control = input.ReadByte(); control != EndOfData; control = input.ReadByte())
        {
            ResetWindowIfAsked(control);
            foreach (ReadOnlyMemory<byte> segment in control >= FirstLzma ? DecodeLzmaChunk(control) : ReadUncompressedChunk(control))
            {
                yield return segment;
            }
        }
    }

    private void ResetWindowIfAsked(int control)
    {
        if (control is >= FirstLzmaWithWindowReset or UncompressedWithWindowReset)
        {
            needsWindowReset = false;
            needsProperties = true;
            window.Clear();
        }
        else if (needsWindowReset)
        {
            throw CompressedDataException.Corrupt();
        }
    }

    private IEnumerable<ReadOnlyMemory<byte>> ReadUncompressedChunk(int control)
    {
        if (control > Uncompressed)
        {
            throw CompressedDataException.Corrupt();
        }

        window.Write(input.ReadBytes(ReadUInt16() + 1));
        return window.TakeNew();
    }

    private IEnumerable<ReadOnlyMemory<byte>> DecodeLzmaChunk(int control)
    {
        if (needsProperties && control < FirstLzmaWithProperties)
        {
            throw CompressedDataException.Corrupt();
        }

        int size = ((control & 0x1F) << 16) + ReadUInt16() + 1;
        int compressedSize = ReadUInt16() + 1;
        ResetState(control);
        long end = input.Position + compressedSize;
        bits.Start(end);
        foreach (ReadOnlyMemory<byte> segment in lzma.Decode(bits, size, mayHaveEndMarker: false))
        {
            yield return segment;
        }

        if (input.Position != end)
        {
            throw CompressedDataException.Corrupt();
        }
    }

    /// <summary>Resets the state as the control byte asks. New properties are the first byte of the chunk and not counted in its compressed size.</summary>
    private void ResetState(int control)
    {
        if (control >= FirstLzmaWithProperties)
        {
            needsProperties = false;
            byte properties = input.ReadByte();
            lzma.SetProperties(LzmaDecoder.AreSupported(properties) ? properties : throw CompressedDataException.Corrupt());
        }
        else if (control >= FirstLzmaWithStateReset)
        {
            lzma.ResetState();
        }
    }

    private int ReadUInt16() => (input.ReadByte() << 8) | input.ReadByte();
}
