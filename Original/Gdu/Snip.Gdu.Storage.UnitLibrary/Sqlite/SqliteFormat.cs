namespace Snip.Gdu.Storage.Sqlite;

/// <summary>The constants of the SQLite 3 file format (sqlite.org's <c>fileformat2.html</c>) that reading and writing share.</summary>
internal static class SqliteFormat
{
    /// <summary>The length of the header that starts page 1.</summary>
    public const int HeaderLength = 100;

    /// <summary>An interior page of an index b-tree.</summary>
    public const byte IndexInterior = 0x02;

    /// <summary>An interior page of a table b-tree.</summary>
    public const byte TableInterior = 0x05;

    /// <summary>A leaf page of an index b-tree.</summary>
    public const byte IndexLeaf = 0x0A;

    /// <summary>A leaf page of a table b-tree.</summary>
    public const byte TableLeaf = 0x0D;

    /// <summary>Gets the 16 bytes every database starts with.</summary>
    public static ReadOnlySpan<byte> Magic => "SQLite format 3\0"u8;

    /// <summary>The longest payload a table leaf's cell holds without an overflow chain.</summary>
    /// <param name="usableSize">A page's bytes without those reserved at its end.</param>
    public static int LargestLocalInTableLeaf(int usableSize) => usableSize - 35;

    /// <summary>The longest payload an index page's cell holds without an overflow chain, so that four cells always fit.</summary>
    /// <param name="usableSize">A page's bytes without those reserved at its end.</param>
    public static int LargestLocalInIndex(int usableSize) => ((usableSize - 12) * 64 / 255) - 23;

    /// <summary>How many bytes of a payload its cell holds; the rest is in an overflow chain.</summary>
    /// <param name="length">The payload's length.</param>
    /// <param name="usableSize">A page's bytes without those reserved at its end.</param>
    /// <param name="largestLocal">The longest payload held whole.</param>
    public static int LocalLength(long length, int usableSize, int largestLocal)
    {
        if (length <= largestLocal)
        {
            return (int)length;
        }

        int smallestLocal = ((usableSize - 12) * 32 / 255) - 23;
        int fillingLastPage = smallestLocal + (int)((length - smallestLocal) % (usableSize - 4));
        return fillingLastPage <= largestLocal ? fillingLastPage : smallestLocal;
    }
}
