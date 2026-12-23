using Snip.Decompression;

namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>Decodes one stream of a compression format whose files may hold several, one after another.</summary>
internal interface ICompressedStreamDecoder
{
    /// <summary>Gets the Python type of the error the format's decompressor raises for bad data (<c>trailing_error</c>).</summary>
    string DataErrorTypeName { get; }

    /// <summary>Whether <paramref name="bytes"/> starts as every stream of the format does (<c>stream_magic</c>).</summary>
    /// <param name="bytes">The bytes at a stream's start.</param>
    bool StartsWithMagic(ReadOnlySpan<byte> bytes);

    /// <summary>Decodes the stream at <paramref name="input"/>'s position and leaves the position after it.</summary>
    /// <param name="input">The compressed file.</param>
    /// <param name="output">Receives the decompressed bytes.</param>
    void DecodeStream(CompressedInput input, DecompressedOutput output);
}
