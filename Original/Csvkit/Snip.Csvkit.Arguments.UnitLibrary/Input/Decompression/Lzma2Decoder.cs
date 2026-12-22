namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>Decodes LZMA2 data: chunks of LZMA or uncompressed data up to an end marker, as liblzma 5.8.4's <c>lzma2_decoder.c</c> does.</summary>
/// <param name="input">The compressed file.</param>
/// <param name="output">Receives the decompressed bytes.</param>
/// <param name="windowSize">The most bytes back a match may copy from.</param>
internal sealed class Lzma2Decoder(CompressedInput input, DecompressedOutput output, uint windowSize)
{
    private const int EndOfData = 0;
    private const int UncompressedWithWindowReset = 1;
    private const int Uncompressed = 2;
    private const int FirstLzma = 0x80;
    private const int FirstLzmaWithStateReset = 0xA0;
    private const int FirstLzmaWithProperties = 0xC0;
    private const int FirstLzmaWithWindowReset = 0xE0;

    private readonly LzmaDecoder lzma = new(output);
    private readonly LzmaRangeDecoder bits = new(input);
    private bool needsWindowReset = true;
    private bool needsProperties = true;

    /// <summary>Decodes the data at the input's position.</summary>
    internal void Decode()
    {
        for (int control = input.ReadByte(); control != EndOfData; control = input.ReadByte())
        {
            ResetWindowIfAsked(control);
            if (control >= FirstLzma)
            {
                DecodeLzmaChunk(control);
            }
            else if (control <= Uncompressed)
            {
                output.Write(input.ReadBytes(ReadUInt16() + 1));
            }
            else
            {
                throw CompressedDataErrors.CorruptLzmaData();
            }
        }
    }

    private void ResetWindowIfAsked(int control)
    {
        if (control is >= FirstLzmaWithWindowReset or UncompressedWithWindowReset)
        {
            needsWindowReset = false;
            needsProperties = true;
            lzma.StartWindow(windowSize);
        }
        else if (needsWindowReset)
        {
            throw CompressedDataErrors.CorruptLzmaData();
        }
    }

    private void DecodeLzmaChunk(int control)
    {
        if (needsProperties && control < FirstLzmaWithProperties)
        {
            throw CompressedDataErrors.CorruptLzmaData();
        }

        int size = ((control & 0x1F) << 16) + ReadUInt16() + 1;
        int compressedSize = ReadUInt16() + 1;
        ResetState(control);
        long end = (long)input.Position + compressedSize;
        bits.Start(end);
        lzma.Decode(bits, size, mayHaveEndMarker: false);
        if (input.Position != end)
        {
            throw CompressedDataErrors.CorruptLzmaData();
        }
    }

    /// <summary>Resets the state as the control byte asks. New properties are the first byte of the chunk and not counted in its compressed size.</summary>
    private void ResetState(int control)
    {
        if (control >= FirstLzmaWithProperties)
        {
            needsProperties = false;
            if (!lzma.TrySetProperties(input.ReadByte()))
            {
                throw CompressedDataErrors.CorruptLzmaData();
            }
        }
        else if (control >= FirstLzmaWithStateReset)
        {
            lzma.ResetState();
        }
    }

    private int ReadUInt16() => (input.ReadByte() << 8) | input.ReadByte();
}
