using System.Buffers.Binary;
using System.Text;

namespace Snip.Gdu.Storage.Badger;

/// <summary>Writes a table as badger does, from the format's description: what <c>snip disk</c> reads and never writes.</summary>
internal static class BadgerFileBuilder
{
    /// <summary>A key with the version badger appends.</summary>
    public static byte[] Versioned(string key, ulong version)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(key);
        byte[] versioned = new byte[bytes.Length + 8];
        bytes.CopyTo(versioned, 0);
        BinaryPrimitives.WriteUInt64BigEndian(versioned.AsSpan(bytes.Length), ulong.MaxValue - version);
        return versioned;
    }

    /// <summary>A log with these entries.</summary>
    public static byte[] Log(params (byte[] Key, byte Meta, byte[] Value)[] entries) =>
        [.. BadgerLog.Header(), .. entries.SelectMany(entry => BadgerLog.Encode(entry.Key, entry.Meta, entry.Value))];

    /// <summary>A manifest that creates, and then deletes, tables.</summary>
    public static byte[] Manifest(params (ulong Id, ulong Operation, ulong Compression, ulong KeyId)[] changes)
    {
        List<byte> set = [];
        foreach ((ulong id, ulong operation, ulong compression, ulong keyId) in changes)
        {
            List<byte> change = [];
            ProtoMessage.WriteNumber(change, 1, id);
            ProtoMessage.WriteNumber(change, 2, operation);
            ProtoMessage.WriteNumber(change, 4, keyId);
            ProtoMessage.WriteNumber(change, 6, compression);
            ProtoMessage.WriteBytes(set, 1, [.. change]);
        }

        return [.. BadgerManifest.Empty(), .. BigEndian(set.Count), .. BigEndian((int)ByteReading.Crc32C([.. set])), .. set];
    }

    /// <summary>A table of blocks of these entries, each value without expiry.</summary>
    /// <param name="compress">Whether the blocks are stored as Snappy, here as literals only.</param>
    /// <param name="blocks">The entries of each block.</param>
    public static byte[] Table(bool compress, params (byte[] Key, byte Meta, byte[] Value)[][] blocks)
    {
        List<byte> table = [];
        List<(int Offset, int Length)> offsets = [];
        foreach ((byte[] Key, byte Meta, byte[] Value)[] entries in blocks)
        {
            byte[] block = Block(entries);
            byte[] stored = compress ? Compress(block) : block;
            offsets.Add((table.Count, stored.Length));
            table.AddRange(stored);
        }

        return [.. table, .. Checked(Index(offsets))];
    }

    /// <summary>What follows a table's blocks: the index with its length, a checksum of it and the checksum's length.</summary>
    public static byte[] Checked(byte[] content)
    {
        byte[] checksum = Checksum(content);
        return [.. content, .. BigEndian(content.Length), .. checksum, .. BigEndian(checksum.Length)];
    }

    /// <summary>A block from its entries, offsets and their count, with the checksum that follows.</summary>
    public static byte[] Sealed(byte[] content)
    {
        byte[] checksum = Checksum(content);
        return [.. content, .. checksum, .. BigEndian(checksum.Length)];
    }

    /// <summary>An index in FlatBuffers' format: a root table holding a vector of tables with an offset and a length.</summary>
    public static byte[] Index(IReadOnlyList<(int Offset, int Length)> blocks)
    {
        // The root's offset, its field list (6 bytes and 2 of padding), the root table, the vector, then each block's list and table.
        List<byte> index = [.. Little(12), .. Short(6), .. Short(8), .. Short(4), .. Short(0), .. Little(8), .. Little(4), .. Little(blocks.Count)];
        int vector = index.Count;
        index.AddRange(new byte[blocks.Count * 4]);
        for (int block = 0; block < blocks.Count; block++)
        {
            int layout = index.Count;
            index.AddRange([.. Short(10), .. Short(12), .. Short(0), .. Short(4), .. Short(8), .. Short(0)]);
            int table = index.Count;
            index.AddRange([.. Little(table - layout), .. Little(blocks[block].Offset), .. Little(blocks[block].Length)]);
            byte[] toTable = Little(table - (vector + (block * 4)));
            for (int i = 0; i < 4; i++)
            {
                index[vector + (block * 4) + i] = toTable[i];
            }
        }

        return [.. index];
    }

    private static byte[] Block((byte[] Key, byte Meta, byte[] Value)[] entries)
    {
        List<byte> block = [];
        List<int> offsets = [];
        byte[] first = entries[0].Key;
        foreach ((byte[] key, byte meta, byte[] value) in entries)
        {
            int shared = offsets.Count == 0 ? 0 : first.AsSpan().CommonPrefixLength(key);
            offsets.Add(block.Count);
            block.AddRange([.. Short(shared), .. Short(key.Length - shared), .. key.AsSpan(shared), meta, 0, 0, .. value]);
        }

        foreach (int offset in offsets)
        {
            block.AddRange(Little(offset));
        }

        block.AddRange(BigEndian(offsets.Count));
        return Sealed([.. block]);
    }

    // One literal whose length takes four bytes.
    private static byte[] Compress(byte[] block)
    {
        List<byte> compressed = [];
        ProtoMessage.WriteVarint(compressed, (ulong)block.Length);
        compressed.AddRange([63 << 2, .. Little(block.Length - 1), .. block]);
        return [.. compressed];
    }

    private static byte[] Checksum(byte[] content)
    {
        List<byte> checksum = [];
        ProtoMessage.WriteNumber(checksum, 2, ByteReading.Crc32C(content));
        return [.. checksum];
    }

    private static byte[] BigEndian(int value)
    {
        byte[] bytes = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(bytes, value);
        return bytes;
    }

    private static byte[] Little(int value)
    {
        byte[] bytes = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        return bytes;
    }

    private static byte[] Short(int value) => [(byte)value, (byte)(value >> 8)];
}
