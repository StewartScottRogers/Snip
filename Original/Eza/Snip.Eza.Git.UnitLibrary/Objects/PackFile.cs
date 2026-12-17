using System.IO.Compression;

namespace Snip.Eza.Git.Objects;

/// <summary>Reads objects from one pack (.pack and its .idx), resolving OFS_DELTA and REF_DELTA chains.</summary>
/// <param name="packPath">The .pack file's path.</param>
/// <param name="index">The pack's index.</param>
internal sealed class PackFile(string packPath, PackIndex index)
{
    private const int OffsetDelta = 6;
    private const int ReferenceDelta = 7;
    private const int IdLength = 20;

    /// <summary>Reads the object with this 20-byte id, or <see langword="null"/> when the pack does not hold it; <paramref name="readBase"/> reads a REF_DELTA's base by id.</summary>
    public GitObject? Read(byte[] id, Func<byte[], GitObject?> readBase)
    {
        long? offset = index.FindOffset(id);
        return offset is null ? null : ReadAt(offset.Value, readBase);
    }

    private GitObject ReadAt(long offset, Func<byte[], GitObject?> readBase)
    {
        Stack<byte[]> deltas = new();
        GitObject? baseObject = null;
        using (FileStream stream = File.OpenRead(packPath))
        {
            while (baseObject is null)
            {
                stream.Position = offset;
                (int type, long size) = ReadEntryHeader(stream);
                switch (type)
                {
                    case OffsetDelta:
                        offset -= ReadOffsetDistance(stream);
                        deltas.Push(Inflate(stream, size));
                        break;
                    case ReferenceDelta:
                        baseObject = ReadReferenceBase(stream, size, deltas, readBase);
                        break;
                    default:
                        baseObject = new GitObject(GitObjectTypeNames.FromPackNumber(type), Inflate(stream, size));
                        break;
                }
            }
        }

        return ApplyDeltas(baseObject, deltas);
    }

    private static GitObject ReadReferenceBase(FileStream stream, long size, Stack<byte[]> deltas, Func<byte[], GitObject?> readBase)
    {
        byte[] baseId = new byte[IdLength];
        stream.ReadExactly(baseId);
        deltas.Push(Inflate(stream, size));
        return readBase(baseId)
            ?? throw new InvalidDataException($"REF_DELTA base {Convert.ToHexStringLower(baseId)} is missing.");
    }

    private static GitObject ApplyDeltas(GitObject baseObject, Stack<byte[]> deltas)
    {
        byte[] content = baseObject.Content;
        while (deltas.TryPop(out byte[]? delta))
        {
            content = GitDeltaApplier.Apply(content, delta);
        }

        return baseObject with { Content = content };
    }

    private static (int Type, long Size) ReadEntryHeader(FileStream stream)
    {
        int current = ReadByte(stream);
        int type = (current >> 4) & 0x7;
        long size = current & 0x0f;
        int shift = 4;
        while ((current & 0x80) != 0)
        {
            current = ReadByte(stream);
            size |= (long)(current & 0x7f) << shift;
            shift += 7;
        }

        return (type, size);
    }

    private static long ReadOffsetDistance(FileStream stream)
    {
        int current = ReadByte(stream);
        long distance = current & 0x7f;
        while ((current & 0x80) != 0)
        {
            current = ReadByte(stream);
            distance = ((distance + 1) << 7) | (long)(current & 0x7f);
        }

        return distance;
    }

    private static int ReadByte(FileStream stream)
    {
        int value = stream.ReadByte();
        return value >= 0 ? value : throw new InvalidDataException("Pack entry runs past the end of the pack.");
    }

    private static byte[] Inflate(FileStream stream, long size)
    {
        using ZLibStream zlib = new(stream, CompressionMode.Decompress, leaveOpen: true);
        byte[] content = new byte[size];
        zlib.ReadExactly(content);
        return content;
    }
}
