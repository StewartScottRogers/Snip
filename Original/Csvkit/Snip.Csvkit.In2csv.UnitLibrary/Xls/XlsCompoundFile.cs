using System.Globalization;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>
/// An OLE2 compound file, as xlrd 2.0.2's <c>CompDoc</c> (<c>compdoc.py</c>) reads one to find the workbook stream:
/// the sector allocation table (SAT) through its master table, the directory, the short-stream container and its table.
/// Every sector of a chain is marked as seen, so a chain that loops or meets another ends in <c>CompDocError</c>; the
/// short-sector chains, which xlrd does not mark and follows for ever, are bounded by their table's length (ADR-0223).
/// </summary>
internal sealed class XlsCompoundFile
{
    /// <summary>The first eight bytes of every compound file.</summary>
    public static readonly byte[] Signature = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    private const int EndOfChain = -2;
    private const int FreeSector = -1;
    private const int MasterTableSector = -4;
    private const int HeaderSize = 512;

    /// <summary>How deep the directory tree may nest: CPython's limit of 1000 calls, less those in2csv is already in.</summary>
    private const int DirectoryDepth = 980;

    private static readonly byte[] LittleEndianMark = [0xFE, 0xFF];

    private readonly byte[] bytes;
    private readonly TextWriter log;
    private readonly int sectorSize;
    private readonly int shortSectorSize;
    private readonly int entriesPerSector;
    private readonly int minimumStandardStream;
    private readonly byte[] seen;
    private readonly List<int> sectorTable = [];
    private readonly List<int> shortSectorTable = [];
    private readonly List<XlsDirectoryEntry> directory = [];
    private readonly byte[] shortStreams;
    private long directoryVisits;

    /// <summary>Reads the file's tables and directory (<c>CompDoc.__init__</c>, lines 84-314).</summary>
    /// <param name="bytes">The file's bytes, which begin with <see cref="Signature"/>.</param>
    /// <param name="log">Where xlrd's warnings go: standard output.</param>
    /// <exception cref="PythonException"><c>CompDocError</c>, or what CPython raises for the damage found.</exception>
    public XlsCompoundFile(byte[] bytes, TextWriter log)
    {
        this.bytes = bytes;
        this.log = log;
        ReadOnlySpan<byte> byteOrder = XlsBytes.Slice(bytes, 28, 2);
        if (!byteOrder.SequenceEqual(LittleEndianMark))
        {
            throw XlsErrors.CompDoc($"Expected \"little-endian\" marker, found {Table.PythonBytes.Repr(byteOrder.ToArray())}");
        }

        (sectorSize, shortSectorSize) = ReadSectorSizes();
        ReadOnlySpan<byte> header = XlsBytes.Fields(bytes, 44, 32);
        int directorySector = XlsBytes.Int32(header[4..]);
        minimumStandardStream = XlsBytes.Int32(header[12..]);
        seen = new byte[Math.Max(0, CountSectors())];
        entriesPerSector = sectorSize / 4;
        ReadSectorTable(ReadMasterTable(XlsBytes.Int32(header[24..]), XlsBytes.Int32(header[28..])));
        ReadDirectory(directorySector);
        XlsDirectoryEntry root = directory[0];
        Assert(root.Kind == 5);
        shortStreams = root.FirstSector < 0 || root.Size == 0
            ? []
            : ReadChain(new SectorSpace(bytes, HeaderSize, sectorTable, sectorSize), root.FirstSector, root.Size, "SSCS", 4);
        ReadShortSectorTable(XlsBytes.Int32(header[16..]), XlsBytes.Int32(header[20..]), root.Size);
    }

    /// <summary><c>locate_named_stream(name)</c> (lines 387-428) for a stream in the root storage.</summary>
    /// <param name="name">The stream's name, matched without case.</param>
    /// <returns>
    /// The stream's bytes and where it starts in them (the whole file when its sectors are contiguous, as xlrd reads
    /// on past the stream's end), or <see langword="null"/> when there is no such stream.
    /// </returns>
    /// <exception cref="PythonException"><c>CompDocError</c> for a damaged stream.</exception>
    public (byte[] Bytes, int Start)? Locate(string name)
    {
        int index = directory[0].Children.FindIndex(child => directory[child].Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return null;
        }

        int entryNumber = directory[0].Children[index];
        XlsDirectoryEntry entry = directory[entryNumber];
        if (entry.Kind != 2)
        {
            throw XlsErrors.CompDoc(entry.Kind == 1 ? "Requested component is a 'storage'" : "Requested stream is not a 'user stream'");
        }

        int dataLength = bytes.Length - HeaderSize;
        if (entry.Size > dataLength)
        {
            throw XlsErrors.CompDoc(string.Create(CultureInfo.InvariantCulture, $"'{name}' stream length ({entry.Size} bytes) > file data size ({dataLength} bytes)"));
        }

        return entry.Size >= minimumStandardStream
            ? LocateStandardStream(entry, name, entryNumber + 6)
            : (ReadChain(new SectorSpace(shortStreams, 0, shortSectorTable, shortSectorSize), entry.FirstSector, entry.Size, name + " (from SSCS)", null), 0);
    }

    /// <summary>Lines 98-113: both sector sizes, powers of two; a preposterous one is replaced with a warning.</summary>
    private (int Sector, int ShortSector) ReadSectorSizes()
    {
        ReadOnlySpan<byte> sizes = XlsBytes.Fields(bytes, 30, 4);
        int power = XlsBytes.UInt16(sizes);
        int shortPower = XlsBytes.UInt16(sizes[2..]);
        if (power > 20)
        {
            Log($"WARNING: sector size (2**{power}) is preposterous; assuming 512 and continuing ...");
            power = 9;
        }

        if (shortPower > power)
        {
            Log($"WARNING: short stream sector size (2**{shortPower}) is preposterous; assuming 64 and continuing ...");
            shortPower = 6;
        }

        if (power != 9 || shortPower != 6)
        {
            Log($"@@@@ sec_size={1 << power} short_sec_size={1 << shortPower}");
        }

        return (1 << power, 1 << shortPower);
    }

    /// <summary>Lines 119-129: the sectors after the header, a last part of one counted with a warning.</summary>
    private int CountSectors()
    {
        int dataLength = bytes.Length - HeaderSize;
        int sectors = (int)Math.Floor((double)dataLength / sectorSize);
        if ((long)sectors * sectorSize == dataLength)
        {
            return sectors;
        }

        Log($"WARNING *** file size ({bytes.Length}) not 512 + multiple of sector size ({sectorSize})");
        return sectors + 1;
    }

    /// <summary>Lines 144-187: the 109 entries of the header, then those of the master table's own chain of sectors.</summary>
    private List<int> ReadMasterTable(int firstSector, int sectorCount)
    {
        List<int> master = [.. XlsBytes.Int32Array(bytes, 76, 109)];
        if (entriesPerSector < 2)
        {
            throw new PythonException("ZeroDivisionError", "division by zero");
        }

        if (HasNoMasterTableChain(firstSector, sectorCount))
        {
            return master;
        }

        int sector = firstSector;
        while (!EndsMasterTable(sector))
        {
            CheckMasterTableSector(sector);
            seen[sector] = 1;
            int[] entries = ReadEntries(sector);
            master.AddRange(entries[..^1]);
            sector = entries[^1];
        }

        return master;
    }

    private static bool HasNoMasterTableChain(int firstSector, int sectorCount) =>
        sectorCount == 0 && firstSector is EndOfChain or FreeSector or 0;

    private static bool EndsMasterTable(int sector) => sector is EndOfChain or FreeSector or MasterTableSector;

    private void CheckMasterTableSector(int sector)
    {
        if (sector >= seen.Length)
        {
            throw XlsErrors.CompDoc(Format($"MSAT extension: accessing sector {sector} but only {seen.Length} in file"));
        }

        if (sector < 0)
        {
            throw XlsErrors.CompDoc(Format($"MSAT extension: invalid sector id: {sector}"));
        }

        if (seen[sector] != 0)
        {
            throw XlsErrors.CompDoc(Format($"MSAT corruption: seen[{sector}] == {seen[sector]}"));
        }
    }

    /// <summary>Lines 196-228: every sector the master table names, one past the file's end skipped with a warning.</summary>
    private void ReadSectorTable(List<int> master)
    {
        bool warned = false;
        foreach (int sector in master.Where(sector => sector is not (FreeSector or EndOfChain)))
        {
            if (sector < seen.Length)
            {
                ReadSectorTableSector(sector);
                continue;
            }

            if (!warned)
            {
                Log($"WARNING *** File is truncated, or OLE2 MSAT is corrupt!!");
                Log($"INFO: Trying to access sector {sector} but only {seen.Length} available");
                warned = true;
            }
        }
    }

    private void ReadSectorTableSector(int sector)
    {
        if (sector < 0)
        {
            throw XlsErrors.CompDoc(Format($"MSAT: invalid sector id: {sector}"));
        }

        if (seen[sector] != 0)
        {
            throw XlsErrors.CompDoc(Format($"MSAT extension corruption: seen[{sector}] == {seen[sector]}"));
        }

        seen[sector] = 2;
        sectorTable.AddRange(ReadEntries(sector));
    }

    private int[] ReadEntries(int sector) => XlsBytes.Int32Array(bytes, HeaderSize + ((long)sector * sectorSize), entriesPerSector);

    /// <summary>Lines 249-258: the directory's entries, each storage then given its children.</summary>
    private void ReadDirectory(int firstSector)
    {
        byte[] stream = ReadChain(new SectorSpace(bytes, HeaderSize, sectorTable, sectorSize), firstSector, null, "directory", 3);
        for (int start = 0; start < stream.Length; start += XlsDirectoryEntry.Length)
        {
            directory.Add(XlsDirectoryEntry.Read(stream, start));
        }

        AddFamily(0, Entry(0).Root, 0);
    }

    /// <summary>
    /// <c>_build_family_tree</c> (lines 60-67): a storage's children, from its binary tree of siblings. A loop ends in
    /// the <c>RecursionError</c> it is in CPython; links that fan out to the same entries again and again, which take
    /// xlrd exponential time, end after about 64 visits for each entry.
    /// </summary>
    private void AddFamily(int parent, int child, int depth)
    {
        if (child < 0)
        {
            return;
        }

        if (depth > DirectoryDepth)
        {
            throw XlsErrors.Recursion();
        }

        if (++directoryVisits > (64L * directory.Count) + (2 * DirectoryDepth))
        {
            throw XlsErrors.CompDoc("directory corruption: entries are linked more than once");
        }

        XlsDirectoryEntry entry = Entry(child);
        AddFamily(parent, entry.Left, depth + 1);
        directory[parent].Children.Add(child);
        AddFamily(parent, entry.Right, depth + 1);
        if (entry.Kind == 1)
        {
            AddFamily(child, entry.Root, depth + 1);
        }
    }

    private XlsDirectoryEntry Entry(int number) => number < directory.Count ? directory[number] : throw XlsErrors.Index("list");

    /// <summary>Lines 291-306: the short sectors' allocation table, read when the short-stream container has a size.</summary>
    private void ReadShortSectorTable(int firstSector, int sectorCount, int containerSize)
    {
        if (sectorCount > 0 && containerSize == 0)
        {
            Log($"WARNING *** OLE2 inconsistency: SSCS size is 0 but SSAT size is non-zero");
        }

        if (containerSize > 0)
        {
            ReadShortSectorTable(firstSector, sectorCount);
        }
    }

    private void ReadShortSectorTable(int firstSector, int sectorCount)
    {
        int sector = firstSector;
        int remaining = sectorCount;
        for (; sector >= 0 && remaining > 0; remaining--)
        {
            Mark(sector, "SSAT", 5);
            shortSectorTable.AddRange(ReadEntries(sector));
            sector = NextInTable(sector);
        }

        Assert(remaining == 0 && sector == EndOfChain);
    }

    /// <summary><c>SAT[sector]</c>.</summary>
    private int NextInTable(int sector) => sector < sectorTable.Count ? sectorTable[sector] : throw XlsErrors.Index("list");

    /// <summary><c>_get_stream</c> (lines 316-367): a chain's sectors joined, up to the size when one is given.</summary>
    private byte[] ReadChain(SectorSpace space, int firstSector, int? size, string name, int? seenMark)
    {
        using MemoryStream joined = new();
        long remaining = size ?? long.MaxValue;
        int steps = 0;
        int sector = firstSector;
        while (sector >= 0)
        {
            MarkOrCount(space, sector, name, seenMark, steps++);
            long taken = Math.Min(space.SectorSize, remaining);
            remaining -= taken;
            joined.Write(XlsBytes.Slice(space.Bytes, space.Start + ((long)sector * space.SectorSize), taken));
            sector = sector < space.Table.Count
                ? space.Table[sector]
                : throw XlsErrors.CompDoc(Format($"OLE2 stream {PythonStrings.Repr(name)}: sector allocation table invalid entry ({sector})"));
        }

        Assert(sector == EndOfChain);
        if (size is int expected && remaining != 0)
        {
            Log($"WARNING *** OLE2 stream {PythonStrings.Repr(name)}: expected size {expected}, actual size {expected - remaining}");
        }

        return joined.ToArray();
    }

    /// <summary>Marks a sector of the file as seen; a short sector has no mark, so its chain may be no longer than its table.</summary>
    private void MarkOrCount(SectorSpace space, int sector, string name, int? seenMark, int steps)
    {
        if (seenMark is int mark)
        {
            Mark(sector, name, mark);
        }
        else if (steps > space.Table.Count)
        {
            throw XlsErrors.CompDoc($"{name} corruption: the sector chain loops");
        }
    }

    private void Mark(int sector, string name, int mark)
    {
        if (sector >= seen.Length)
        {
            throw XlsErrors.Index("array");
        }

        if (seen[sector] != 0)
        {
            throw XlsErrors.CompDoc(Format($"{name} corruption: seen[{sector}] == {seen[sector]}"));
        }

        seen[sector] = mark <= byte.MaxValue ? (byte)mark : throw new PythonException("OverflowError", "unsigned byte integer is greater than maximum");
    }

    /// <summary>
    /// <c>_locate_stream</c> (lines 430-480): the file itself and an offset when the chain is contiguous, else the
    /// sectors joined whole. The mark is the entry's number plus 6, which must fit xlrd's array of unsigned bytes.
    /// </summary>
    private (byte[] Bytes, int Start) LocateStandardStream(XlsDirectoryEntry entry, string name, int seenMark)
    {
        if (entry.FirstSector < 0)
        {
            throw XlsErrors.CompDoc(Format($"_locate_stream: start_sid ({entry.FirstSector}) is -ve"));
        }

        long sectorLimit = (long)Math.Floor((entry.Size + sectorSize - 1.0) / sectorSize);
        List<int> chain = [];
        int sector = entry.FirstSector;
        while (sector >= 0)
        {
            Mark(sector, name, seenMark);
            chain.Add(sector);
            if (chain.Count > sectorLimit)
            {
                throw XlsErrors.CompDoc(Format($"{name}: size exceeds expected {sectorLimit * sectorSize} bytes; corrupt?"));
            }

            sector = NextInTable(sector);
        }

        Assert(sector == EndOfChain && chain.Count == sectorLimit);
        return IsContiguous(chain)
            ? (bytes, HeaderSize + (chain[0] * sectorSize))
            : (JoinSectors(chain), 0);
    }

    private static bool IsContiguous(List<int> chain) => chain.Skip(1).Select((sector, index) => sector == chain[index] + 1).All(follows => follows);

    private byte[] JoinSectors(List<int> chain)
    {
        using MemoryStream joined = new();
        foreach (int sector in chain)
        {
            joined.Write(XlsBytes.Slice(bytes, HeaderSize + ((long)sector * sectorSize), sectorSize));
        }

        return joined.ToArray();
    }

    private static void Assert(bool condition)
    {
        if (!condition)
        {
            throw XlsErrors.Assertion();
        }
    }

    private static string Format(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    private void Log(FormattableString line) => log.Write(Format(line) + "\n");


    /// <summary>Where a chain's sectors are: the file after its header, or the short-stream container.</summary>
    /// <param name="Bytes">The bytes that hold the sectors.</param>
    /// <param name="Start">The first sector's position.</param>
    /// <param name="Table">The allocation table: each sector's next one.</param>
    /// <param name="SectorSize">A sector's size in bytes.</param>
    private sealed record SectorSpace(byte[] Bytes, int Start, List<int> Table, int SectorSize);
}
