using System.Text;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>
/// The shared strings of a BIFF8 workbook, from its <c>SST</c> record and the <c>CONTINUE</c> records after it: xlrd
/// 2.0.2's <c>unpack_SST_table</c> (<c>book.py</c> lines 1378-1474). A string may break off at a record's end, the
/// rest then opening with an options byte of its own.
/// </summary>
internal sealed class XlsSharedStrings
{
    private readonly IReadOnlyList<byte[]> records;
    private int recordIndex;
    private byte[] data;
    private long position = 8;

    private XlsSharedStrings(IReadOnlyList<byte[]> records)
    {
        this.records = records;
        data = records[0];
    }

    /// <summary>Reads the table.</summary>
    /// <param name="records">The <c>SST</c> record's data, then each <c>CONTINUE</c> record's.</param>
    /// <returns>The strings.</returns>
    /// <exception cref="Agate.Csv.PythonException">What CPython raises for a damaged table.</exception>
    /// <exception cref="DecoderFallbackException">A string is not UTF-16.</exception>
    public static List<string> Read(IReadOnlyList<byte[]> records)
    {
        int count = XlsBytes.Int32(records[0], 4);
        XlsSharedStrings table = new(records);
        List<string> strings = [];
        for (int index = 0; index < count; index++)
        {
            strings.Add(table.ReadString(isLast: index == count - 1));
        }

        return strings;
    }

    private string ReadString(bool isLast)
    {
        int length = XlsBytes.UInt16(data, position);
        byte options = XlsBytes.At(data, position + 2);
        position += 3;
        int runs = 0;
        if ((options & 8) != 0)
        {
            runs = XlsBytes.UInt16(data, position);
            position += 2;
        }

        int phoneticSize = (options & 4) != 0 ? ReadPhoneticSize() : 0;
        string text = ReadCharacters(length, options);
        SkipRuns(runs);
        position += phoneticSize;
        if (position >= data.Length)
        {
            MoveToNextRecord(isLast);
        }

        return text;
    }

    /// <summary>The phonetic text's size; a negative one, which sends xlrd back over the same strings, is refused (ADR-0223).</summary>
    private int ReadPhoneticSize()
    {
        int size = XlsBytes.Int32(data, position);
        position += 4;
        return size >= 0 ? size : throw XlsErrors.Xlrd("SST corruption: a string's phonetic size is negative");
    }

    private string ReadCharacters(int length, byte options)
    {
        StringBuilder text = new();
        int missing = length;
        while (true)
        {
            bool isWide = (options & 1) != 0;
            int width = isWide ? 2 : 1;
            int available = (int)Math.Min((data.Length - position) / width, missing);
            text.Append(XlsText.Decode(XlsBytes.Slice(data, position, available * width), isWide ? XlsText.Utf16 : XlsText.Latin1));
            position += available * width;
            missing -= available;
            if (missing == 0)
            {
                return text.ToString();
            }

            OpenRecord(recordIndex + 1);
            options = XlsBytes.At(data, 0);
            position = 1;
        }
    }

    /// <summary>Each formatting run is four bytes, never split over two records.</summary>
    private void SkipRuns(int runs)
    {
        for (int run = 0; run < runs; run++)
        {
            if (position == data.Length)
            {
                OpenRecord(recordIndex + 1);
                position = 0;
            }

            XlsBytes.Fields(data, position, 4);
            position += 4;
        }
    }

    /// <summary>The next string starts in the next record, past what the last one's phonetic text took of it.</summary>
    private void MoveToNextRecord(bool isLast)
    {
        position -= data.Length;
        if (recordIndex + 1 < records.Count)
        {
            OpenRecord(recordIndex + 1);
        }
        else if (!isLast)
        {
            throw XlsErrors.Assertion();
        }
    }

    private void OpenRecord(int index)
    {
        data = index < records.Count ? records[index] : throw XlsErrors.Index("list");
        recordIndex = index;
    }
}
