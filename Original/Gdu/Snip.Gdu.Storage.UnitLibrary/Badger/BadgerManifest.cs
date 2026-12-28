using System.Buffers.Binary;

namespace Snip.Gdu.Storage.Badger;

/// <summary>The <c>MANIFEST</c> of a badger database: a header, then change sets that add and remove table files.</summary>
internal static class BadgerManifest
{
    /// <summary>The file's name.</summary>
    public const string FileName = "MANIFEST";

    private const int HeaderLength = 8;
    private const ushort Version = 8;
    private const ulong Delete = 1;
    private const ulong Snappy = 1;

    private static ReadOnlySpan<byte> Magic => "Bdgr"u8;

    /// <summary>A manifest that lists no table.</summary>
    public static byte[] Empty()
    {
        byte[] manifest = new byte[HeaderLength];
        Magic.CopyTo(manifest);
        BinaryPrimitives.WriteUInt16BigEndian(manifest.AsSpan(6), Version);
        return manifest;
    }

    /// <summary>Reads which table files the database holds. A change set cut short ends the list, as in badger.</summary>
    /// <returns>Whether each table's blocks are compressed with Snappy, by the table's number.</returns>
    /// <exception cref="BadgerCorruptException">The file is no manifest badger 4 reads, or names what <c>snip disk</c> cannot.</exception>
    public static Dictionary<ulong, bool> ReadTables(ReadOnlyMemory<byte> manifest)
    {
        CheckHeader(manifest.Span);
        Dictionary<ulong, bool> tables = [];
        long offset = HeaderLength;
        while (offset <= manifest.Length - HeaderLength)
        {
            uint length = ByteReading.BigEndian32(manifest, offset);
            uint checksum = ByteReading.BigEndian32(manifest, offset + 4);
            offset += HeaderLength;
            if (length > manifest.Length - offset)
            {
                break;
            }

            ReadOnlyMemory<byte> changes = ByteReading.Slice(manifest, offset, length);
            if (ByteReading.Crc32C(changes.Span) != checksum)
            {
                throw new BadgerCorruptException("manifest has checksum mismatch");
            }

            Apply(tables, changes);
            offset += length;
        }

        return tables;
    }

    private static void CheckHeader(ReadOnlySpan<byte> manifest)
    {
        if (manifest.Length < HeaderLength || !manifest.StartsWith(Magic))
        {
            throw new BadgerCorruptException("manifest has bad magic");
        }

        ushort version = BinaryPrimitives.ReadUInt16BigEndian(manifest[6..]);
        if (version != Version)
        {
            throw new BadgerCorruptException(
                $"manifest has unsupported version: {version} (we support {Version}).\nPlease see "
                + "https://github.com/dgraph-io/badger/blob/main/docs/troubleshooting.md#i-see-manifest-has-unsupported-version-x-we-support-y-error on how to fix this");
        }

        ushort external = BinaryPrimitives.ReadUInt16BigEndian(manifest[4..]);
        if (external != 0)
        {
            throw new BadgerCorruptException($"cannot open DB because the external magic number doesn't match, expected: 0, version present in manifest: {external}");
        }
    }

    private static void Apply(Dictionary<ulong, bool> tables, ReadOnlyMemory<byte> changes)
    {
        foreach (ProtoField change in ProtoMessage.Read(changes).Where(field => field.Number == 1))
        {
            ApplyChange(tables, change.Bytes);
        }
    }

    private static void ApplyChange(Dictionary<ulong, bool> tables, ReadOnlyMemory<byte> change)
    {
        Dictionary<int, ulong> fields = [];
        foreach (ProtoField field in ProtoMessage.Read(change))
        {
            fields[field.Number] = field.Value;
        }

        // 1 is the table's number, 2 the operation, 4 the key of an encrypted table and 6 its compression.
        ulong id = fields.GetValueOrDefault(1);
        if (fields.GetValueOrDefault(2) == Delete)
        {
            tables.Remove(id);
            return;
        }

        ulong compression = fields.GetValueOrDefault(6);
        if (fields.GetValueOrDefault(4) != 0 || compression > Snappy)
        {
            throw new BadgerCorruptException("a table is encrypted or compressed with a method gdu does not use");
        }

        if (!tables.TryAdd(id, compression == Snappy))
        {
            throw new BadgerCorruptException($"MANIFEST invalid, table {id} exists");
        }
    }
}
