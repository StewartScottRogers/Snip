using Snip.Decompression;

namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>Decodes bzip2 streams with the shared <see cref="Bzip2Decoder"/>, raising Python's errors.</summary>
internal sealed class Bzip2StreamDecoder : ICompressedStreamDecoder
{
    private readonly Bzip2Decoder decoder = new();

    /// <inheritdoc/>
    public string DataErrorTypeName => CompressedDataErrors.Bzip2TypeName;

    /// <inheritdoc/>
    public bool StartsWithMagic(ReadOnlySpan<byte> bytes) => Bzip2Decoder.StartsWithMagic(bytes);

    /// <inheritdoc/>
    public void DecodeStream(CompressedInput input, DecompressedOutput output)
    {
        try
        {
            output.Write(decoder.DecodeStream(input));
        }
        catch (CompressedDataException error)
        {
            throw CompressedDataErrors.FromBzip2(error);
        }
    }
}
