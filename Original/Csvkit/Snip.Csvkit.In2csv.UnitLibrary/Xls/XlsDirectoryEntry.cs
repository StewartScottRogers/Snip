using System.Text;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>One 128-byte entry of a compound file's directory: xlrd's <c>DirNode</c> (<c>compdoc.py</c> lines 33-57).</summary>
/// <param name="Name">The storage's or stream's name.</param>
/// <param name="Kind">1 for a storage, 2 for a stream, 5 for the root.</param>
/// <param name="Left">The entry before this one among its siblings, negative for none.</param>
/// <param name="Right">The entry after this one among its siblings, negative for none.</param>
/// <param name="Root">A storage's topmost child, negative for none.</param>
/// <param name="FirstSector">The stream's first sector.</param>
/// <param name="Size">The stream's size in bytes.</param>
internal sealed record XlsDirectoryEntry(string Name, byte Kind, int Left, int Right, int Root, int FirstSector, int Size)
{
    /// <summary>An entry's size in bytes.</summary>
    public const int Length = 128;

    private static readonly UnicodeEncoding Utf16 = new(bigEndian: false, byteOrderMark: false, throwOnInvalidBytes: true);

    /// <summary>Gets the entries in this storage, in name order.</summary>
    public List<int> Children { get; } = [];

    /// <summary>Unpacks one entry.</summary>
    /// <param name="directory">The directory stream.</param>
    /// <param name="start">The entry's position in it.</param>
    /// <returns>The entry.</returns>
    /// <exception cref="Agate.Csv.PythonException"><c>struct.error</c> for an entry the stream cuts short.</exception>
    /// <exception cref="DecoderFallbackException">The name is not UTF-16.</exception>
    public static XlsDirectoryEntry Read(byte[] directory, int start)
    {
        ReadOnlySpan<byte> links = XlsBytes.Fields(directory, start + 64, 16);
        ReadOnlySpan<byte> extent = XlsBytes.Fields(directory, start + 116, 8);
        return new XlsDirectoryEntry(
            ReadName(directory, start, XlsBytes.UInt16(links)),
            links[2],
            XlsBytes.Int32(links[4..]),
            XlsBytes.Int32(links[8..]),
            XlsBytes.Int32(links[12..]),
            XlsBytes.Int32(extent),
            XlsBytes.Int32(extent[4..]));
    }

    /// <summary><c>dent[0:cbufsize - 2]</c>, without the closing NUL; a size of 1 slices from the entry's end.</summary>
    private static string ReadName(byte[] directory, int start, int size)
    {
        if (size == 0)
        {
            return string.Empty;
        }

        int length = size == 1 ? Length - 1 : Math.Min(size - 2, Length);
        return Utf16.GetString(XlsBytes.Slice(directory, start, length));
    }
}
