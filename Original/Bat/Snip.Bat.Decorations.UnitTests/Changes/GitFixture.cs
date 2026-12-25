using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Snip.Bat.Decorations.Changes;

namespace Snip.Bat.Decorations.Tests.Changes;

/// <summary>Builds Git repositories byte by byte in a <see cref="FakeGitRepositoryFiles"/>: loose objects, indexes and packs.</summary>
internal sealed class GitFixture
{
    public GitFixture(string? root = null)
    {
        Root = root ?? Path.GetFullPath(Path.Combine(Path.GetTempPath(), "snip-fake-repository"));
        GitDirectory = Path.Combine(Root, ".git");
        Objects = Path.Combine(GitDirectory, "objects");
        Files.Add(Path.Combine(GitDirectory, "HEAD"), Encoding.ASCII.GetBytes("ref: refs/heads/master\n"));
    }

    public FakeGitRepositoryFiles Files { get; } = new();

    public string Root { get; }

    public string GitDirectory { get; }

    public string Objects { get; }

    public static byte[] Ascii(string text) => Encoding.ASCII.GetBytes(text);

    public static string ObjectId(string type, byte[] content) =>
        Convert.ToHexStringLower(SHA1.HashData([.. Ascii($"{type} {content.Length}\0"), .. content]));

    public static byte[] Deflate(byte[] bytes)
    {
        using MemoryStream compressed = new();
        using (ZLibStream deflater = new(compressed, CompressionLevel.Optimal))
        {
            deflater.Write(bytes);
        }

        return compressed.ToArray();
    }

    public string WorkingPath(string relative) => Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar));

    public void AddWorkingFile(string relative, string content) => Files.Add(WorkingPath(relative), Ascii(content));

    public string AddLooseObject(string type, byte[] content)
    {
        string id = ObjectId(type, content);
        AddRawLooseObject(id, Deflate([.. Ascii($"{type} {content.Length}\0"), .. content]));
        return id;
    }

    public void AddRawLooseObject(string id, byte[] stored) => Files.Add(Path.Combine(Objects, id[..2], id[2..]), stored);

    /// <summary>Tracks a file: stores its blob and writes a version 2 index holding it alone.</summary>
    public void Track(string relative, string indexedContent)
    {
        string id = AddLooseObject("blob", Ascii(indexedContent));
        WriteIndex(2, (relative, id, 0));
    }

    public void WriteIndex(uint version, params (string Path, string Id, int Stage)[] entries) =>
        Files.Add(Path.Combine(GitDirectory, "index"), Index(version, entries));

    public static byte[] Index(uint version, params (string Path, string Id, int Stage)[] entries)
    {
        List<byte> bytes = [.. Ascii("DIRC"), .. BigEndian(version), .. BigEndian((uint)entries.Length)];
        byte[] previous = [];
        foreach ((string path, string id, int stage) in entries)
        {
            byte[] name = Encoding.UTF8.GetBytes(path);
            bool extended = version == 3;
            int start = bytes.Count;
            bytes.AddRange(new byte[40]);
            bytes.AddRange(Convert.FromHexString(id));
            ushort flags = (ushort)((stage << 12) | Math.Min(name.Length, 0xFFF) | (extended ? 0x4000 : 0));
            bytes.AddRange([(byte)(flags >> 8), (byte)flags]);
            if (extended)
            {
                bytes.AddRange([0, 0]);
            }

            if (version == 4)
            {
                int common = CommonPrefix(previous, name);
                bytes.AddRange(OffsetVarint(previous.Length - common));
                bytes.AddRange(name[common..]);
                bytes.Add(0);
            }
            else
            {
                bytes.AddRange(name);
                int length = bytes.Count - start;
                int padded = (length + 8) & ~7;
                bytes.AddRange(new byte[padded - length]);
            }

            previous = name;
        }

        return [.. bytes];
    }

    public static byte[] BigEndian(uint value)
    {
        byte[] bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }

    public static byte[] OffsetVarint(long value)
    {
        List<byte> bytes = [(byte)(value & 0x7F)];
        while ((value >>= 7) > 0)
        {
            value--;
            bytes.Insert(0, (byte)(0x80 | (value & 0x7F)));
        }

        return [.. bytes];
    }

    public static byte[] SizeVarint(long value)
    {
        List<byte> bytes = [];
        do
        {
            byte next = (byte)(value & 0x7F);
            value >>= 7;
            bytes.Add(value > 0 ? (byte)(next | 0x80) : next);
        }
        while (value > 0);

        return [.. bytes];
    }

    /// <summary>Writes <c>objects/pack/pack-{name}.pack</c> and its version 2 <c>.idx</c>.</summary>
    public void AddPack(string name, IReadOnlyList<PackEntry> entries, bool largeOffsets = false)
    {
        List<byte> pack = [.. Ascii("PACK"), .. BigEndian(2), .. BigEndian((uint)entries.Count)];
        List<(byte[] Id, long Offset)> index = [];
        foreach (PackEntry entry in entries)
        {
            index.Add((Convert.FromHexString(entry.Id), pack.Count));
            pack.AddRange(entry.Bytes(pack.Count));
        }

        string directory = Path.Combine(Objects, "pack");
        Files.Add(Path.Combine(directory, $"pack-{name}.pack"), [.. pack]);
        Files.Add(Path.Combine(directory, $"pack-{name}.idx"), PackIndex(index, largeOffsets));
    }

    public static byte[] PackIndex(List<(byte[] Id, long Offset)> objects, bool largeOffsets)
    {
        List<(byte[] Id, long Offset)> sorted = [.. objects.OrderBy(entry => Convert.ToHexString(entry.Id), StringComparer.Ordinal)];
        List<byte> bytes = [0xFF, 0x74, 0x4F, 0x63, .. BigEndian(2)];
        for (int slot = 0; slot < 256; slot++)
        {
            bytes.AddRange(BigEndian((uint)sorted.Count(entry => entry.Id[0] <= slot)));
        }

        sorted.ForEach(entry => bytes.AddRange(entry.Id));
        sorted.ForEach(_ => bytes.AddRange(BigEndian(0)));
        for (int position = 0; position < sorted.Count; position++)
        {
            bytes.AddRange(BigEndian(largeOffsets ? 0x80000000u | (uint)position : (uint)sorted[position].Offset));
        }

        if (largeOffsets)
        {
            foreach ((byte[] _, long offset) in sorted)
            {
                byte[] large = new byte[8];
                BinaryPrimitives.WriteUInt64BigEndian(large, (ulong)offset);
                bytes.AddRange(large);
            }
        }

        return [.. bytes];
    }

    private static int CommonPrefix(byte[] first, byte[] second)
    {
        int length = 0;
        while (length < first.Length && length < second.Length && first[length] == second[length])
        {
            length++;
        }

        return length;
    }
}

/// <summary>One entry of a pack being built: a whole object or a delta.</summary>
/// <param name="Id">The object name the index lists it under.</param>
/// <param name="Type">The pack type: 1 to 4 whole, 6 offset delta, 7 reference delta.</param>
/// <param name="Payload">The content (or delta) to deflate.</param>
/// <param name="BaseOffset">For an offset delta, the base entry's offset.</param>
/// <param name="BaseId">For a reference delta, the base object's name.</param>
internal sealed record PackEntry(string Id, int Type, byte[] Payload, long BaseOffset = 0, string? BaseId = null)
{
    public byte[] Bytes(long offset)
    {
        List<byte> bytes = [];
        long size = Payload.Length;
        byte first = (byte)((Type << 4) | (int)(size & 0x0F));
        size >>= 4;
        bytes.Add(size > 0 ? (byte)(first | 0x80) : first);
        while (size > 0)
        {
            byte next = (byte)(size & 0x7F);
            size >>= 7;
            bytes.Add(size > 0 ? (byte)(next | 0x80) : next);
        }

        if (Type == 6)
        {
            bytes.AddRange(GitFixture.OffsetVarint(offset - BaseOffset));
        }

        if (Type == 7)
        {
            bytes.AddRange(Convert.FromHexString(BaseId!));
        }

        bytes.AddRange(GitFixture.Deflate(Payload));
        return [.. bytes];
    }
}
