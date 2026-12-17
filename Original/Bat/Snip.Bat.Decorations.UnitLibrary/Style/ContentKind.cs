namespace Snip.Bat.Decorations.Style;

/// <summary>
/// What bat found an input to hold, which decides the header's mark and the grid's corners.
/// </summary>
public enum ContentKind
{
    /// <summary>UTF-8 or other text.</summary>
    Text,

    /// <summary>No bytes: the header says <c>&lt;EMPTY&gt;</c>.</summary>
    Empty,

    /// <summary>Binary content: the header says <c>&lt;BINARY&gt;</c>.</summary>
    Binary,

    /// <summary>UTF-16 little endian text: the header says <c>&lt;UTF-16LE&gt;</c>.</summary>
    Utf16LittleEndian,

    /// <summary>UTF-16 big endian text: the header says <c>&lt;UTF-16BE&gt;</c>.</summary>
    Utf16BigEndian,
}
