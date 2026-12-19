using System.Buffers.Binary;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.In2csv.Dbf;

/// <summary>
/// dbfread 2.0.7's <c>memo.py</c>: a Visual FoxPro <c>.fpt</c> file (big-endian block size and memo headers, a
/// memo type), a dBASE III <c>.dbt</c> file (512-byte blocks ending at <c>0x1A</c>) or a dBASE IV one (a length
/// header, ending at <c>0x1F</c>).
/// </summary>
internal sealed class DbfMemoFile
{
    private const int DbaseBlockSize = 512;
    private const int FoxProText = 0x1;

    private readonly DbfBytes file;
    private readonly Func<long, DbfMemo?> read;

    private DbfMemoFile(byte[] bytes, Func<DbfMemoFile, Func<long, DbfMemo?>> reader)
    {
        file = new DbfBytes(bytes);
        read = reader(this);
    }

    /// <summary><c>open_memofile(filename, dbversion)</c>: by the name's <c>.fpt</c> extension, else by the dBASE version.</summary>
    /// <param name="fileName">The memo file's name.</param>
    /// <param name="bytes">Its bytes.</param>
    /// <param name="databaseVersion">The table's version byte; 0x83 is dBASE III.</param>
    /// <returns>The memo file.</returns>
    /// <exception cref="PythonException"><c>struct.error</c> for a FoxPro file shorter than its 512-byte header.</exception>
    public static DbfMemoFile Open(string fileName, byte[] bytes, int databaseVersion)
    {
        if (fileName.EndsWith(".fpt", StringComparison.OrdinalIgnoreCase))
        {
            byte[] header = DbfBytes.Exactly(new DbfBytes(bytes).Read(512), 512);
            int blockSize = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(6));
            return new DbfMemoFile(bytes, memo => index => memo.ReadFoxPro(index, blockSize));
        }

        return databaseVersion == 0x83
            ? new DbfMemoFile(bytes, memo => memo.ReadDbase3)
            : new DbfMemoFile(bytes, memo => memo.ReadDbase4);
    }

    /// <summary><c>memofile[index]</c>: None for an index of zero or less.</summary>
    /// <param name="index">The memo's block number.</param>
    /// <returns>The memo, or <see langword="null"/>.</returns>
    public DbfMemo? Get(long index) => index <= 0 ? null : read(index);

    /// <summary><c>VFPMemoFile.__getitem__</c>: a type and length header, then exactly that many bytes.</summary>
    private DbfMemo ReadFoxPro(long index, int blockSize)
    {
        file.Position = index * blockSize;
        byte[] header = DbfBytes.Exactly(file.Read(8), 8);
        uint type = BinaryPrimitives.ReadUInt32BigEndian(header);
        uint length = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(4));
        byte[] data = file.Read(length);
        return data.Length == length
            ? new DbfMemo(data, type != FoxProText)
            : throw new PythonException("OSError", "EOF reached while reading memo");
    }

    /// <summary><c>DB3MemoFile.__getitem__</c>: 512-byte blocks up to the first <c>0x1A</c> or the end of the file.</summary>
    private DbfMemo ReadDbase3(long index)
    {
        file.Position = index * DbaseBlockSize;
        List<byte> data = [];
        while (true)
        {
            byte[] block = file.Read(DbaseBlockSize);
            if (block.Length == 0)
            {
                return new DbfMemo([.. data], false);
            }

            data.AddRange(block);
            int end = data.IndexOf(0x1A);
            if (end >= 0)
            {
                return new DbfMemo([.. data.Take(end)], false);
            }
        }
    }

    /// <summary><c>DB4MemoFile.__getitem__</c>: a reserved word and a length, that many bytes, cut at the first <c>0x1F</c>.</summary>
    private DbfMemo ReadDbase4(long index)
    {
        file.Position = index * DbaseBlockSize;
        byte[] header = DbfBytes.Exactly(file.Read(8), 8);
        byte[] data = file.Read(BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(4)));
        int end = Array.IndexOf(data, (byte)0x1F);
        return new DbfMemo(end < 0 ? data : data[..end], false);
    }
}
