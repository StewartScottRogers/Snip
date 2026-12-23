using System.IO.Compression;

namespace Snip.Gdu.Scanner.Archives;

/// <summary>
/// The decompressed bytes of a gzip file, refused when the file ends too early or holds something else after its last
/// member, as Go's <c>compress/gzip</c> refuses it. <see cref="GZipStream"/> alone ends there without saying so.
/// </summary>
/// <remarks>
/// <see cref="GZipStream"/> is given the file followed by one more gzip member that holds a marker. It asks for bytes
/// past the file only once it has given all the file's data, so what it gives from then on is the marker when the file was
/// whole, and anything else when it was not. It stops short of the marker at bytes that start no member.
/// </remarks>
internal sealed class GzipTarStream : ForwardReadStream
{
    // The magic number and the only compression method.
    private static readonly byte[] Magic = [0x1f, 0x8b, 8];
    private static readonly byte[] Marker = "snip: end of gzip"u8.ToArray();
    private static readonly byte[] MarkerMember = Compress(Marker);

    private readonly FollowedStream _compressed;
    private readonly GZipStream _decompressed;
    private bool _hasEnded;

    /// <summary>Starts reading a gzip file.</summary>
    /// <param name="file">The file, which can seek and stays the caller's to close.</param>
    /// <exception cref="UnreadableArchiveException">It does not start as a gzip file.</exception>
    public GzipTarStream(Stream file)
    {
        Span<byte> magic = stackalloc byte[Magic.Length];
        ArchiveStream.Fill(file, magic);
        if (!magic.SequenceEqual(Magic))
        {
            throw new UnreadableArchiveException("it is not a gzip file");
        }

        file.Position = 0;
        _compressed = new FollowedStream(file, MarkerMember);
        _decompressed = new GZipStream(_compressed, CompressionMode.Decompress);
    }

    /// <inheritdoc/>
    /// <exception cref="UnreadableArchiveException">The file ends too early, or holds something else after its last member.</exception>
    /// <exception cref="InvalidDataException">The compressed data is damaged.</exception>
    public override int Read(Span<byte> buffer)
    {
        if (_hasEnded)
        {
            return 0;
        }

        int read = _decompressed.Read(buffer);
        if (read > 0 && !_compressed.IsPastEnd)
        {
            return read;
        }

        CheckMarker(buffer[..read]);
        _hasEnded = true;
        return 0;
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        _decompressed.Dispose();
        base.Dispose(disposing);
    }

    private void CheckMarker(ReadOnlySpan<byte> start)
    {
        // One byte more than the marker, so that more than the marker shows.
        Span<byte> rest = stackalloc byte[Marker.Length + 1];
        int length = _decompressed.ReadAtLeast(rest, rest.Length, throwOnEndOfStream: false);
        bool isMarker = Marker.AsSpan().StartsWith(start) && Marker.AsSpan(start.Length).SequenceEqual(rest[..length]);
        if (!isMarker)
        {
            throw new UnreadableArchiveException("its gzip data is not whole");
        }
    }

    private static byte[] Compress(byte[] bytes)
    {
        using MemoryStream compressed = new();
        using (GZipStream gzip = new(compressed, CompressionLevel.NoCompression, leaveOpen: true))
        {
            gzip.Write(bytes);
        }

        return compressed.ToArray();
    }
}
