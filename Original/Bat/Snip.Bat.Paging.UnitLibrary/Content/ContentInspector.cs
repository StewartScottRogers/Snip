namespace Snip.Bat.Paging.Content;

/// <summary>
/// Decides an input's <see cref="ContentType"/> from its first bytes, as bat 0.27.0 does through
/// content_inspector and its own zip-signature check (src/input.rs).
/// </summary>
public static class ContentInspector
{
    /// <summary>The number of leading bytes the check looks at.</summary>
    public const int InspectionLimit = 1024;

    private static readonly (byte[] Mark, ContentType Type)[] ByteOrderMarks =
    [
        ([0xEF, 0xBB, 0xBF], ContentType.Utf8Bom),
        ([0x00, 0x00, 0xFE, 0xFF], ContentType.Utf32BigEndian),
        ([0xFF, 0xFE, 0x00, 0x00], ContentType.Utf32LittleEndian),
        ([0xFE, 0xFF], ContentType.Utf16BigEndian),
        ([0xFF, 0xFE], ContentType.Utf16LittleEndian),
    ];

    private static readonly byte[][] BinarySignatures =
    [
        "%PDF"u8.ToArray(),
        [0x50, 0x4B, 0x03, 0x04],
        [0x50, 0x4B, 0x05, 0x06],
        [0x50, 0x4B, 0x07, 0x08],
    ];

    /// <summary>
    /// Inspects the start of an input.
    /// </summary>
    /// <param name="content">The input's bytes; only the first <see cref="InspectionLimit"/> are read.</param>
    /// <returns>The content type, or <see langword="null"/> for an empty input, as bat has it.</returns>
    public static ContentType? Inspect(ReadOnlySpan<byte> content)
    {
        if (content.IsEmpty)
        {
            return null;
        }

        ReadOnlySpan<byte> prefix = content[..Math.Min(content.Length, InspectionLimit)];
        foreach ((byte[] mark, ContentType type) in ByteOrderMarks)
        {
            if (prefix.StartsWith(mark))
            {
                return type;
            }
        }

        return prefix.Contains((byte)0) || StartsWithBinarySignature(prefix) ? ContentType.Binary : ContentType.Utf8;
    }

    private static bool StartsWithBinarySignature(ReadOnlySpan<byte> prefix)
    {
        foreach (byte[] signature in BinarySignatures)
        {
            if (prefix.StartsWith(signature))
            {
                return true;
            }
        }

        return false;
    }
}
