namespace Snip.Gdu.Scanner.Archives;

/// <summary>
/// Reads the entries of a tar file as Go's <c>archive/tar</c> does, passing over their data. The base class library's
/// reader is not used: it refuses other archives than Go does, reads no sparse sizes, and does not bound the metadata.
/// </summary>
/// <param name="stream">The tar file, at its start.</param>
/// <param name="cancellationToken">Stops the reading, which decompresses all of a compressed archive.</param>
internal sealed class TarReader(Stream stream, CancellationToken cancellationToken)
{
    /// <summary>The longest metadata one entry may have, as in Go: its PAX records, its long path, or its map of holes.</summary>
    public const int MaximumMetadataLength = 1 << 20;

    private readonly byte[] _passedOver = new byte[64 * 1024];
    private long _data;
    private int _padding;

    /// <summary>Reads the next entry.</summary>
    /// <returns>The entry, or <see langword="null"/> at the end of the archive.</returns>
    /// <exception cref="UnreadableArchiveException">The archive is damaged.</exception>
    /// <exception cref="OperationCanceledException">The reading was stopped.</exception>
    public TarEntry? ReadNext()
    {
        PaxRecords records = PaxRecords.Parse([]);
        string longPath = string.Empty;
        while (ReadHeader() is TarHeader header)
        {
            if (!TarEntryType.IsMetadata(header.Type))
            {
                return ToEntry(header, records, longPath);
            }

            byte[] metadata = ReadMetadata();
            if (header.Type == TarEntryType.GlobalHeader)
            {
                PaxRecords.Parse(metadata);
                return new TarEntry(header.Type, header.Path, 0, header.ModificationTime);
            }

            if (header.Type == TarEntryType.ExtendedHeader)
            {
                records = PaxRecords.Parse(metadata);
            }
            else if (header.Type == TarEntryType.GnuLongPath)
            {
                longPath = TarHeader.TextIn(metadata);
            }
        }

        return null;
    }

    private TarHeader? ReadHeader()
    {
        cancellationToken.ThrowIfCancellationRequested();
        PassOverData();
        int padding = _padding;
        _padding = 0;

        // As in Go, an archive that ends in the padding after an entry is whole.
        if (stream.ReadAtLeast(_passedOver.AsSpan(0, padding), padding, throwOnEndOfStream: false) < padding || TarHeader.Read(stream) is not TarHeader header)
        {
            return null;
        }

        ExpectData(header.Type, header.Size);
        return header;
    }

    private void ExpectData(char type, long size)
    {
        _data = TarEntryType.HasNoData(type) ? 0 : size;
        ThrowIf(_data < 0, "an entry has a negative size");
        _padding = (int)(-_data & (TarHeader.BlockSize - 1));
    }

    private byte[] ReadMetadata()
    {
        ThrowIf(_data > MaximumMetadataLength, "an entry's metadata is too long");
        byte[] metadata = new byte[_data];
        ArchiveStream.Fill(stream, metadata);
        _data = 0;
        return metadata;
    }

    private void PassOverData()
    {
        if (stream.CanSeek)
        {
            ThrowIf(_data > stream.Length - stream.Position, "it ends inside an entry");
            stream.Position += _data;
            _data = 0;
        }

        while (_data > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int read = stream.Read(_passedOver, 0, (int)Math.Min(_data, _passedOver.Length));
            ThrowIf(read == 0, "it ends inside an entry");
            _data -= read;
        }
    }

    private TarEntry ToEntry(TarHeader header, PaxRecords records, string longPath)
    {
        records.CheckUnusedNumbers();
        string path = PathOf(header, records, longPath);
        DateTimeOffset modified = records.ModificationTime ?? header.ModificationTime;
        long size = records.Size ?? header.Size;
        char type = TypeOf(header, path);
        ExpectData(type, size);
        if (type == TarEntryType.GnuSparse)
        {
            return new TarEntry(type, path, header.ReadSparseSize(stream), modified);
        }

        TarEntry entry = new(type, path, size, modified);
        return records.IsSparse ? WithHoles(entry, records) : entry;
    }

    private static TarEntry WithHoles(TarEntry entry, PaxRecords records)
    {
        ThrowIf(TarEntryType.HasNoData(entry.Type), "an entry without data has holes");
        return entry with { Path = records.SparsePath ?? entry.Path, Size = records.SparseSize ?? entry.Size };
    }

    private static string PathOf(TarHeader header, PaxRecords records, string longPath) =>
        longPath.Length > 0 ? longPath : records.Path ?? header.Path;

    private static char TypeOf(TarHeader header, string path) =>
        header.Type != TarEntryType.OldRegularFile ? header.Type
        : path.EndsWith('/') ? TarEntryType.Directory
        : TarEntryType.RegularFile;

    private static void ThrowIf(bool refused, string reason)
    {
        if (refused)
        {
            throw new UnreadableArchiveException(reason);
        }
    }
}
