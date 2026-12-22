using System.Buffers.Binary;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>
/// A table leaf cell's payload: the part on the page, then the rest from its chain of overflow pages (<c>fileformat2.html</c>
/// 1.6 and 1.7).
/// </summary>
internal static class SqlitePayload
{
    private const int PageNumberLength = 4;

    /// <summary>Reads the payload that starts at <paramref name="offset"/> and moves the offset past the cell.</summary>
    /// <exception cref="Sql.SqlException">The payload is longer than the file, or runs off its page or its chain.</exception>
    internal static byte[] Read(SqlitePages pages, byte[] page, long length, ref int offset)
    {
        // Checked before anything is allocated: a crafted length may be any 64-bit number.
        if (length < 0 || length > Math.Min(pages.Capacity, Array.MaxLength))
        {
            throw SqliteErrors.Malformed();
        }

        int local = LocalLength((int)length, pages.UsableSize, LargestLocalInTableLeaf(pages.UsableSize));
        bool overflows = local < length;
        int end = offset + local + (overflows ? PageNumberLength : 0);
        if (end > page.Length)
        {
            throw SqliteErrors.Malformed();
        }

        byte[] payload = new byte[length];
        page.AsSpan(offset, local).CopyTo(payload);
        offset = end;
        if (overflows)
        {
            ReadOverflow(pages, NextPage(page.AsSpan(end - PageNumberLength)), payload.AsSpan(local));
        }

        return payload;
    }

    /// <summary>The most payload a table leaf page keeps in one cell: 1.6's X, U-35 for a page of U usable bytes.</summary>
    internal static int LargestLocalInTableLeaf(int usableSize) => usableSize - 35;

    /// <summary>
    /// How much of a payload stays on its b-tree page: with U usable bytes, P payload, X the most a cell of that kind of
    /// page keeps, M = ((U-12)*32/255)-23 and K = M+((P-M)%(U-4)), all of it when P is at most X, else K when K is at most
    /// X, else M.
    /// </summary>
    internal static int LocalLength(int length, int usableSize, int largestLocal)
    {
        if (length <= largestLocal)
        {
            return length;
        }

        int smallestLocal = ((usableSize - 12) * 32 / 255) - 23;
        int fillingLastPage = smallestLocal + ((length - smallestLocal) % (usableSize - 4));
        return fillingLastPage <= largestLocal ? fillingLastPage : smallestLocal;
    }

    private static void ReadOverflow(SqlitePages pages, long next, Span<byte> rest)
    {
        while (!rest.IsEmpty)
        {
            // The chain's last page names page 0, so a chain shorter than its payload fails here too.
            byte[] page = pages.Take(next);
            next = NextPage(page);
            ReadOnlySpan<byte> content = page.AsSpan(PageNumberLength);
            int taken = Math.Min(content.Length, rest.Length);
            content[..taken].CopyTo(rest);
            rest = rest[taken..];
        }
    }

    private static uint NextPage(ReadOnlySpan<byte> bytes) => BinaryPrimitives.ReadUInt32BigEndian(bytes);
}
