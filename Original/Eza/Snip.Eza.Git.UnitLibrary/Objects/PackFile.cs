using System.Buffers.Binary;
using Snip.Eza.Git.Files;
using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Git.Objects;

/// <summary>Reads objects from one pack (.pack and its .idx), resolving OFS_DELTA and REF_DELTA chains.</summary>
/// <param name="packPath">The .pack file's path.</param>
/// <param name="index">The pack's index.</param>
internal sealed class PackFile(string packPath, PackIndex index)
{
    private const int OffsetDelta = 6;
    private const int ReferenceDelta = 7;
    private const int IdLength = 20;
    private const int HeaderLength = 12;

    // git itself makes chains of at most 4,095 deltas. Each counts as this many bytes more than it holds, which bounds their number too.
    private const int CostOfDelta = 1 << 15;

    // A base named by its id is read by recursion, which the stack bounds.
    private const int MaximumReferenceDepth = 500;
    private const int MaximumSizeShift = 56;

    /// <summary>Reads one object by its binary id, given how many bases named by id lead to it.</summary>
    /// <param name="id">The 20-byte id.</param>
    /// <param name="referenceDepth">The number of bases named by id that lead to it, itself included.</param>
    /// <returns>The object, or <see langword="null"/> when the database does not hold it.</returns>
    public delegate GitObject? BaseReader(byte[] id, int referenceDepth);

    /// <summary>Opens the pack beside an index.</summary>
    /// <param name="indexPath">The .idx file's path.</param>
    /// <returns>The pack, or <see langword="null"/> when either file is missing or malformed or they do not belong together.</returns>
    public static PackFile? OpenOrNull(string indexPath)
    {
        try
        {
            string packPath = Path.ChangeExtension(indexPath, ".pack");
            PackIndex index = PackIndex.Load(GitFileReader.Read(indexPath) ?? []);
            return SystemRegularFile.Exists(packPath) && Belongs(packPath, index) ? new PackFile(packPath, index) : null;
        }
        catch (Exception exception) when (GitUnreadable.Is(exception))
        {
            return null;
        }
    }

    /// <summary>Reads the object with this 20-byte id, or <see langword="null"/> when the pack does not hold it; <paramref name="readBase"/> reads a REF_DELTA's base by id.</summary>
    /// <param name="id">The object's id.</param>
    /// <param name="referenceDepth">How many bases named by id lead to this object.</param>
    /// <param name="readBase">Reads a REF_DELTA's base.</param>
    /// <exception cref="InvalidDataException">The entry is malformed or its deltas have no end.</exception>
    public GitObject? Read(byte[] id, int referenceDepth, BaseReader readBase)
    {
        long? offset = index.FindOffset(id);
        return offset is null ? null : ReadAt(offset.Value, referenceDepth, readBase);
    }

    private static bool Belongs(string packPath, PackIndex index)
    {
        using FileStream stream = File.OpenRead(packPath);
        if (stream.Length < HeaderLength + IdLength)
        {
            return false;
        }

        byte[] header = new byte[HeaderLength];
        stream.ReadExactly(header);
        byte[] trailer = new byte[IdLength];
        stream.Seek(-IdLength, SeekOrigin.End);
        stream.ReadExactly(trailer);
        return header.AsSpan().StartsWith("PACK"u8)
            && BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(8)) == index.Count
            && index.PackChecksum.SequenceEqual(trailer);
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
        for (int shift = 4; (current & 0x80) != 0 && shift < MaximumSizeShift; shift += 7)
        {
            current = ReadByte(stream);
            size |= (long)(current & 0x7f) << shift;
        }

        return (type, size);
    }

    private static long ReadOffsetDistance(FileStream stream)
    {
        int current = ReadByte(stream);
        long distance = current & 0x7f;
        while ((current & 0x80) != 0 && distance < stream.Length)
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

    private GitObject ReadAt(long offset, int referenceDepth, BaseReader readBase)
    {
        if (referenceDepth > MaximumReferenceDepth)
        {
            throw new InvalidDataException("Bases named by id have no end.");
        }

        Stack<byte[]> deltas = new();
        GitObject? baseObject = null;
        using (FileStream stream = File.OpenRead(packPath))
        {
            while (baseObject is null)
            {
                CheckEntry(offset, stream.Length, deltas);
                stream.Position = offset;
                (int type, long size) = ReadEntryHeader(stream);
                switch (type)
                {
                    case OffsetDelta:
                        offset -= ReadOffsetDistance(stream);
                        deltas.Push(GitObjectInflater.Inflate(stream, size));
                        break;
                    case ReferenceDelta:
                        byte[] baseId = new byte[IdLength];
                        stream.ReadExactly(baseId);
                        deltas.Push(GitObjectInflater.Inflate(stream, size));
                        baseObject = readBase(baseId, referenceDepth + 1)
                            ?? throw new InvalidDataException($"REF_DELTA base {Convert.ToHexStringLower(baseId)} is missing.");
                        break;
                    default:
                        baseObject = new GitObject(GitObjectTypeNames.FromPackNumber(type), GitObjectInflater.Inflate(stream, size));
                        break;
                }
            }
        }

        return ApplyDeltas(baseObject, deltas);
    }

    // A delta may name itself, or two each other, and each may inflate to far more than it holds.
    private static void CheckEntry(long offset, long packLength, Stack<byte[]> deltas)
    {
        bool isTooMuch = deltas.Sum(delta => (long)delta.Length + CostOfDelta) > GitObjectInflater.MaximumLength;
        bool isOutside = offset < HeaderLength | offset >= packLength;
        if (isOutside || isTooMuch)
        {
            throw new InvalidDataException("A pack entry stands outside its pack or its deltas have no end.");
        }
    }
}
