using Snip.Decompression;

namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>
/// Decodes <c>.xz</c> streams and the older <c>.lzma</c> streams with the shared decoders, raising Python's errors. They
/// are told apart by their first byte as liblzma's <c>auto_decoder.c</c> does.
/// </summary>
internal sealed class LzmaAutoStreamDecoder : ICompressedStreamDecoder
{
    private readonly XzDecoder xz = new();

    /// <inheritdoc/>
    public string DataErrorTypeName => CompressedDataErrors.LzmaTypeName;

    /// <inheritdoc/>
    public bool StartsWithMagic(ReadOnlySpan<byte> bytes) => bytes.StartsWith(XzDecoder.HeaderMagic);

    /// <inheritdoc/>
    public void DecodeStream(CompressedInput input, DecompressedOutput output)
    {
        bool isXz = input.Peek(1).StartsWith(XzDecoder.HeaderMagic[..1]);
        try
        {
            output.Write(isXz ? xz.DecodeStream(input) : LzmaAloneDecoder.DecodeStream(input));
        }
        catch (CompressedDataException error)
        {
            throw CompressedDataErrors.FromLzma(error);
        }
    }
}
