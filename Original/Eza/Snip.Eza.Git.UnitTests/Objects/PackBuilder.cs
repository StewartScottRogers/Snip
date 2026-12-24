using System.Buffers.Binary;
using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

/// <summary>Writes a pack and its version 2 index by hand, entry by entry.</summary>
internal sealed class PackBuilder
{
    private readonly MemoryStream pack = new();
    private readonly List<(byte[] Id, long Offset)> entries = [];

    public PackBuilder() => pack.Write([.. "PACK"u8, 0, 0, 0, 2, 0, 0, 0, 0]);

    public static byte[] Id(byte first, byte second = 0)
    {
        byte[] id = new byte[20];
        id[0] = first;
        id[1] = second;
        return id;
    }

    public long AddWhole(byte[] id, GitObjectType type, byte[] content) => Add(id, (int)type, content, _ => []);

    public long AddOffsetDelta(byte[] id, long baseOffset, byte[] delta) => Add(id, 6, delta, offset => EncodeDistance(offset - baseOffset));

    public long AddReferenceDelta(byte[] id, byte[] baseId, byte[] delta) => Add(id, 7, delta, _ => baseId);

    public byte[] BuildIndex(bool largeOffsets = false)
    {
        (byte[] Id, long Offset)[] sorted = [.. entries.OrderBy(entry => Convert.ToHexString(entry.Id), StringComparer.Ordinal)];
        using MemoryStream index = new();
        index.Write([0xff, 0x74, 0x4f, 0x63, 0, 0, 0, 2]);
        for (int bucket = 0; bucket < 256; bucket++)
        {
            WriteUInt32(index, (uint)sorted.Count(entry => entry.Id[0] <= bucket));
        }

        foreach ((byte[] id, long _) in sorted)
        {
            index.Write(id);
        }

        index.Write(new byte[sorted.Length * 4]);
        for (int position = 0; position < sorted.Length; position++)
        {
            WriteUInt32(index, largeOffsets ? 0x80000000 | (uint)position : (uint)sorted[position].Offset);
        }

        foreach ((byte[] _, long offset) in largeOffsets ? sorted : [])
        {
            byte[] large = new byte[8];
            BinaryPrimitives.WriteUInt64BigEndian(large, (ulong)offset);
            index.Write(large);
        }

        index.Write(new byte[40]);
        return index.ToArray();
    }

    /// <summary>The pack's bytes: the entries between a header that counts them and a checksum of zeros, as the index has it.</summary>
    public byte[] BuildPack()
    {
        byte[] bytes = [.. pack.ToArray(), .. new byte[20]];
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(8), entries.Count);
        return bytes;
    }

    /// <summary>An entry of the given type and claimed size whose content is raw bytes.</summary>
    public long AddRaw(byte[] id, params byte[] bytes)
    {
        long offset = pack.Position;
        pack.Write(bytes);
        entries.Add((id, offset));
        return offset;
    }

    public void Write(string objectsDirectory, string name, bool largeOffsets = false)
    {
        string packDirectory = Path.Combine(objectsDirectory, "pack");
        Directory.CreateDirectory(packDirectory);
        File.WriteAllBytes(Path.Combine(packDirectory, name + ".pack"), BuildPack());
        File.WriteAllBytes(Path.Combine(packDirectory, name + ".idx"), BuildIndex(largeOffsets));
    }

    private static void WriteUInt32(MemoryStream stream, uint value)
    {
        byte[] bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        stream.Write(bytes);
    }

    private static byte[] EncodeDistance(long distance)
    {
        List<byte> bytes = [(byte)(distance & 0x7f)];
        while ((distance >>= 7) != 0)
        {
            distance--;
            bytes.Insert(0, (byte)(0x80 | (distance & 0x7f)));
        }

        return [.. bytes];
    }

    private long Add(byte[] id, int type, byte[] content, Func<long, byte[]> prefix)
    {
        long offset = pack.Position;
        long size = content.Length;
        int first = (type << 4) | (int)(size & 0x0f);
        size >>= 4;
        pack.WriteByte((byte)(size > 0 ? first | 0x80 : first));
        while (size > 0)
        {
            int next = (int)(size & 0x7f);
            size >>= 7;
            pack.WriteByte((byte)(size > 0 ? next | 0x80 : next));
        }

        pack.Write(prefix(offset));
        pack.Write(TemporaryGitRepository.Compress(content));
        entries.Add((id, offset));
        return offset;
    }
}
