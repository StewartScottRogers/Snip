namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// Reads one object from a pack file (<c>objects/pack/pack-*.pack</c>), resolving offset and reference deltas.
/// </summary>
internal sealed class GitPackFile(byte[] pack, GitObjectStore store)
{
    private const int OffsetDelta = 6;
    private const int ReferenceDelta = 7;
    private const int MaximumDeltaDepth = 512;

    /// <summary>Reads the object whose entry starts at an offset.</summary>
    public GitObject ReadAt(long offset, int depth)
    {
        RequireEntryInPack(offset, depth);
        GitByteReader reader = new(pack, (int)offset);
        int type = ReadType(reader);
        return type switch
        {
            OffsetDelta => ApplyDelta(ReadAt(offset - reader.ReadOffsetVarint(), depth + 1), reader),
            ReferenceDelta => ApplyDelta(ReadReferencedBase(reader, depth), reader),
            >= (int)GitObjectType.Commit and <= (int)GitObjectType.Tag => new GitObject((GitObjectType)type, ZLibInflater.Inflate(pack, reader.Position)),
            _ => throw new InvalidDataException("A pack entry has an unknown type."),
        };
    }

    private void RequireEntryInPack(long offset, int depth)
    {
        if (depth > MaximumDeltaDepth || offset <= 0 || offset >= pack.Length)
        {
            throw new InvalidDataException("A pack entry's offset or delta chain is out of range.");
        }
    }

    private GitObject ReadReferencedBase(GitByteReader reader, int depth) =>
        store.Read(reader.ReadObjectId(), depth + 1) ?? throw new InvalidDataException("A delta's base object is missing.");

    private static int ReadType(GitByteReader reader)
    {
        byte next = reader.ReadByte();
        int type = (next >> 4) & 7;
        while ((next & 0x80) != 0)
        {
            next = reader.ReadByte();
        }

        return type;
    }

    private GitObject ApplyDelta(GitObject source, GitByteReader reader) =>
        new(source.Type, GitDelta.Apply(source.Content, ZLibInflater.Inflate(pack, reader.Position)));
}
