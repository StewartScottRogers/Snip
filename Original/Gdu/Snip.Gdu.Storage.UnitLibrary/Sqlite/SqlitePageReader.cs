using System.Buffers.Binary;

namespace Snip.Gdu.Storage.Sqlite;

/// <summary>Reads a database's pages, each once: a page asked for again is part of a cycle, so the file is malformed.</summary>
internal sealed class SqlitePageReader
{
    private readonly Stream _stream;
    private readonly int _pageSize;
    private readonly uint _pageCount;
    private readonly HashSet<uint> _read = [];

    /// <summary>Initializes a new instance of the <see cref="SqlitePageReader"/> class from the database's header.</summary>
    /// <param name="stream">The database, seekable.</param>
    /// <exception cref="SqliteCorruptException">The header is cut short or out of range, or pages are missing.</exception>
    public SqlitePageReader(Stream stream)
    {
        _stream = stream;
        byte[] header = ReadAt(0, SqliteFormat.HeaderLength);
        int storedSize = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(16));
        _pageSize = storedSize == 1 ? 65536 : storedSize;
        UsableSize = _pageSize - header[20];
        _pageCount = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(28));
        if (_pageSize < 512 || UsableSize < 480 || (long)_pageCount * _pageSize > stream.Length)
        {
            throw new SqliteCorruptException();
        }
    }

    /// <summary>Gets a page's bytes without those reserved at its end.</summary>
    public int UsableSize { get; }

    /// <summary>Gets the database's length in bytes, which no payload can exceed.</summary>
    public long Length => _stream.Length;

    /// <summary>Reads a page.</summary>
    /// <param name="number">Its number, from 1.</param>
    /// <exception cref="SqliteCorruptException">The page does not exist or was read before.</exception>
    public byte[] Read(uint number)
    {
        if (number == 0 || number > _pageCount || !_read.Add(number))
        {
            throw new SqliteCorruptException();
        }

        return ReadAt((number - 1L) * _pageSize, UsableSize);
    }

    private byte[] ReadAt(long position, int length)
    {
        byte[] bytes = new byte[length];
        _stream.Position = position;
        return _stream.ReadAtLeast(bytes, length, throwOnEndOfStream: false) == length ? bytes : throw new SqliteCorruptException();
    }
}
