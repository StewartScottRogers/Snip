using System.Text;

namespace Snip.Gdu.Scanner.Archives;

/// <summary>
/// One 512-byte tar header, in any format Go's <c>archive/tar</c> reads: V7, USTAR and PAX, GNU, or star. A header whose
/// checksum or a number in it is wrong makes the archive unreadable, as in Go.
/// </summary>
internal sealed class TarHeader
{
    /// <summary>The size of a block, which headers and data are padded to.</summary>
    public const int BlockSize = 512;

    private const int ChecksumOffset = 148;
    private const int ChecksumLength = 8;

    private readonly byte[] _block;
    private readonly bool _isGnu;

    private TarHeader(byte[] block)
    {
        _block = block;
        ThrowIf(!HasRightChecksum(), "a header's checksum is wrong");
        Type = (char)block[156];
        Size = NumberAt(124, 12);
        ModificationTime = ArchiveTime.FromUnixSeconds(NumberAt(136, 12));
        CheckNumbers((100, 8), (108, 8), (116, 8));
        bool hasUstarMagic = block.AsSpan(257).StartsWith("ustar\0"u8);
        _isGnu = block.AsSpan(257).StartsWith("ustar  \0"u8);
        string prefix = string.Empty;
        if (hasUstarMagic || _isGnu)
        {
            CheckNumbers((329, 8), (337, 8));
            prefix = _isGnu ? ReadMisplacedPrefix() : ReadPrefix();
        }

        string name = TextAt(0, 100);
        Path = prefix.Length > 0 ? $"{prefix}/{name}" : name;
    }

    /// <summary>Gets the entry's type.</summary>
    public char Type { get; }

    /// <summary>Gets the entry's path.</summary>
    public string Path { get; }

    /// <summary>Gets the size of the entry's data.</summary>
    public long Size { get; }

    /// <summary>Gets the entry's modification time.</summary>
    public DateTimeOffset ModificationTime { get; }

    /// <summary>Reads the next header.</summary>
    /// <param name="stream">The tar file, at the start of a block.</param>
    /// <returns>The header, or <see langword="null"/> at the end of the archive: two blocks of zeros, or the end of the file at a block's start.</returns>
    /// <exception cref="UnreadableArchiveException">The block is not a header.</exception>
    public static TarHeader? Read(Stream stream)
    {
        byte[] block = new byte[BlockSize];
        if (!ArchiveStream.TryFill(stream, block))
        {
            return null;
        }

        if (!IsZero(block))
        {
            return new TarHeader(block);
        }

        ThrowIf(ArchiveStream.TryFill(stream, block) && !IsZero(block), "a block of zeros stands before a header");
        return null;
    }

    /// <summary>Reads the real size of a file with holes in GNU tar's old format, and passes over the blocks that hold the rest of its map.</summary>
    /// <param name="stream">The tar file, just after this header.</param>
    /// <exception cref="UnreadableArchiveException">This is not such a header, or the map is damaged.</exception>
    public long ReadSparseSize(Stream stream)
    {
        ThrowIf(!_isGnu, "a sparse file is not in GNU tar's format");
        long size = NumberAt(483, 12);
        bool isExtended = _block[482] != 0;
        byte[] extension = new byte[BlockSize];
        for (int read = 0; isExtended; read += BlockSize)
        {
            ThrowIf(read >= TarReader.MaximumMetadataLength, "a sparse file's map is too long");
            ArchiveStream.Fill(stream, extension);
            isExtended = extension[504] != 0;
        }

        return size;
    }

    /// <summary>Decodes text up to its first NUL.</summary>
    /// <param name="bytes">The bytes that hold it.</param>
    public static string TextIn(ReadOnlySpan<byte> bytes)
    {
        int end = bytes.IndexOf((byte)0);
        return Encoding.UTF8.GetString(end < 0 ? bytes : bytes[..end]);
    }

    private static bool IsZero(ReadOnlySpan<byte> block) => !block.ContainsAnyExcept((byte)0);

    // POSIX adds up unsigned bytes, but Sun's tar signed ones; the checksum itself counts as spaces.
    private bool HasRightChecksum()
    {
        long unsigned = ChecksumLength * ' ';
        long signed = unsigned;
        for (int index = 0; index < BlockSize; index++)
        {
            if (index is < ChecksumOffset or >= ChecksumOffset + ChecksumLength)
            {
                unsigned += _block[index];
                signed += (sbyte)_block[index];
            }
        }

        long? stored = TarNumber.ParseOctal(_block.AsSpan(ChecksumOffset, ChecksumLength));
        return stored == unsigned || stored == signed;
    }

    // star keeps two times where USTAR has the end of its longer prefix.
    private string ReadPrefix()
    {
        if (!_block.AsSpan(508).SequenceEqual("tar\0"u8))
        {
            return TextAt(345, 155);
        }

        CheckNumbers((476, 12), (488, 12));
        return TextAt(345, 131);
    }

    // Go before 1.8 wrote a USTAR prefix over the two times of a GNU header; Go still reads it when they are no numbers.
    private string ReadMisplacedPrefix()
    {
        bool holdsTimes = TarNumber.Parse(_block.AsSpan(345, 12)) is not null && TarNumber.Parse(_block.AsSpan(357, 12)) is not null;
        string prefix = holdsTimes ? string.Empty : TextAt(345, 155);
        return Ascii.IsValid(prefix) ? prefix : string.Empty;
    }

    private string TextAt(int offset, int length) => TextIn(_block.AsSpan(offset, length));

    private void CheckNumbers(params ReadOnlySpan<(int Offset, int Length)> fields)
    {
        foreach ((int offset, int length) in fields)
        {
            NumberAt(offset, length);
        }
    }

    private long NumberAt(int offset, int length) =>
        TarNumber.Parse(_block.AsSpan(offset, length)) ?? throw new UnreadableArchiveException("a header holds something else where a number belongs");

    private static void ThrowIf(bool refused, string reason)
    {
        if (refused)
        {
            throw new UnreadableArchiveException(reason);
        }
    }
}
