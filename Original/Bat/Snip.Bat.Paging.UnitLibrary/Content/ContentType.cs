namespace Snip.Bat.Paging.Content;

/// <summary>
/// What bat 0.27.0's content check (content_inspector) finds the start of an input to be.
/// </summary>
public enum ContentType
{
    /// <summary>Text without a byte order mark, read as UTF-8.</summary>
    Utf8,

    /// <summary>Text that starts with the UTF-8 byte order mark <c>EF BB BF</c>.</summary>
    Utf8Bom,

    /// <summary>Text that starts with the UTF-16 little-endian byte order mark <c>FF FE</c>.</summary>
    Utf16LittleEndian,

    /// <summary>Text that starts with the UTF-16 big-endian byte order mark <c>FE FF</c>.</summary>
    Utf16BigEndian,

    /// <summary>Text that starts with the UTF-32 little-endian byte order mark <c>FF FE 00 00</c>; bat reads it as UTF-8.</summary>
    Utf32LittleEndian,

    /// <summary>Text that starts with the UTF-32 big-endian byte order mark <c>00 00 FE FF</c>; bat reads it as UTF-8.</summary>
    Utf32BigEndian,

    /// <summary>Binary content: a NUL byte in the first 1024 bytes, or a PDF or zip signature at the start.</summary>
    Binary,
}
