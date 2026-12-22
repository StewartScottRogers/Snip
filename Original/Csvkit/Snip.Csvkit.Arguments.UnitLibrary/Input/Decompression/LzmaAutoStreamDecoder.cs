namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>Decodes <c>.xz</c> streams and the older <c>.lzma</c> streams, told apart by their first byte as liblzma's <c>auto_decoder.c</c> does.</summary>
internal sealed class LzmaAutoStreamDecoder : ICompressedStreamDecoder
{
    /// <inheritdoc/>
    public string DataErrorTypeName => CompressedDataErrors.LzmaTypeName;

    /// <inheritdoc/>
    public bool StartsWithMagic(ReadOnlySpan<byte> bytes) => bytes.StartsWith(XzStream.HeaderMagic);

    /// <inheritdoc/>
    public void DecodeStream(CompressedInput input, DecompressedOutput output)
    {
        if (input.Unread.StartsWith(XzStream.HeaderMagic[..1]))
        {
            XzStream.Decode(input, output);
        }
        else
        {
            LzmaAloneStream.Decode(input, output);
        }
    }
}
