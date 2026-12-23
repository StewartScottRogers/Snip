using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Snip.Gdu.Scanner.Archives;

/// <summary>Builds the archives the tests read, block by block, so that each can be wrong in one place.</summary>
internal static class ArchiveBytes
{
    /// <summary>2020-01-02 03:04:04 UTC, which MS-DOS times (two seconds apart) can hold.</summary>
    public static readonly DateTimeOffset Modified = new(2020, 1, 2, 3, 4, 4, TimeSpan.Zero);

    /// <summary>Two blocks of zeros, which end a tar file.</summary>
    public static readonly byte[] TarEnd = new byte[1024];

    public static byte[] Join(params byte[][] parts) => [.. parts.SelectMany(part => part)];

    public static byte[] Gzip(byte[] bytes)
    {
        using MemoryStream compressed = new();
        using (GZipStream gzip = new(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(bytes);
        }

        return compressed.ToArray();
    }

    /// <summary>A tar header with its checksum; <paramref name="change"/> edits it before that is added up.</summary>
    public static byte[] TarHeader(string path, long size = 0, char type = '0', string magic = "ustar\000", Action<byte[]>? change = null)
    {
        byte[] block = new byte[512];
        Put(block, 0, path);
        Put(block, 100, "0000644\0");
        Put(block, 108, "0000000\0");
        Put(block, 116, "0000000\0");
        Put(block, 124, Convert.ToString(size, 8).PadLeft(11, '0') + "\0");
        Put(block, 136, Convert.ToString(Modified.ToUnixTimeSeconds(), 8).PadLeft(11, '0') + "\0");
        block[156] = (byte)type;
        Put(block, 257, magic);
        change?.Invoke(block);
        Put(block, 148, "        ");
        Put(block, 148, Convert.ToString(block.Sum(value => value), 8).PadLeft(6, '0') + "\0 ");
        return block;
    }

    /// <summary>A tar header and its data, padded to whole blocks.</summary>
    public static byte[] TarFile(string path, byte[] data, char type = '0', string magic = "ustar\000", Action<byte[]>? change = null) =>
        [.. TarHeader(path, data.Length, type, magic, change), .. data, .. new byte[-data.Length & 511]];

    /// <summary>PAX records about the next entry.</summary>
    public static byte[] Pax(params string[] records) => TarFile("PaxHeaders/x", Encoding.UTF8.GetBytes(string.Concat(records.Select(PaxRecord))), 'x');

    /// <summary>One PAX record with the length it takes.</summary>
    public static string PaxRecord(string keyAndValue)
    {
        int rest = Encoding.UTF8.GetByteCount(keyAndValue) + 2;
        int length = rest + 1;
        while (length != rest + length.ToString().Length)
        {
            length++;
        }

        return $"{length} {keyAndValue}\n";
    }

    /// <summary>A zip file's central directory entry, without the local header the reader never looks at.</summary>
    public static byte[] ZipEntry(string path, uint size = 0, uint compressedSize = 0, byte[]? extra = null, byte system = 0, uint attributes = 0, uint offset = 0, string comment = "")
    {
        byte[] name = Encoding.UTF8.GetBytes(path);
        byte[] header = new byte[46];
        Put(header, 0, "PK\u0001\u0002");
        header[5] = system;
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(12), (3 << 11) | (4 << 5) | 2);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(14), (40 << 9) | (1 << 5) | 2);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(20), compressedSize);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(24), size);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(28), (ushort)name.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(30), (ushort)(extra?.Length ?? 0));
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(32), (ushort)comment.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(38), attributes);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(42), offset);
        return [.. header, .. name, .. extra ?? [], .. Encoding.ASCII.GetBytes(comment)];
    }

    /// <summary>The record that ends a zip file.</summary>
    public static byte[] ZipEnd(int records, uint directorySize, uint directoryOffset = 0, string comment = "", int? commentLength = null)
    {
        byte[] end = new byte[22];
        Put(end, 0, "PK\u0005\u0006");
        BinaryPrimitives.WriteUInt16LittleEndian(end.AsSpan(10), (ushort)records);
        BinaryPrimitives.WriteUInt32LittleEndian(end.AsSpan(12), directorySize);
        BinaryPrimitives.WriteUInt32LittleEndian(end.AsSpan(16), directoryOffset);
        BinaryPrimitives.WriteUInt16LittleEndian(end.AsSpan(20), (ushort)(commentLength ?? comment.Length));
        return [.. end, .. Encoding.ASCII.GetBytes(comment)];
    }

    /// <summary>A zip file holding nothing but a central directory.</summary>
    public static byte[] Zip(params byte[][] entries)
    {
        byte[] directory = Join(entries);
        return [.. directory, .. ZipEnd(entries.Length, (uint)directory.Length)];
    }

    /// <summary>An extra field of a zip entry, or an attribute of an NTFS one.</summary>
    public static byte[] ExtraField(ushort tag, params byte[] content)
    {
        byte[] field = new byte[4];
        BinaryPrimitives.WriteUInt16LittleEndian(field, tag);
        BinaryPrimitives.WriteUInt16LittleEndian(field.AsSpan(2), (ushort)content.Length);
        return [.. field, .. content];
    }

    public static void Put(byte[] block, int offset, string text) => Encoding.UTF8.GetBytes(text).CopyTo(block, offset);
}
