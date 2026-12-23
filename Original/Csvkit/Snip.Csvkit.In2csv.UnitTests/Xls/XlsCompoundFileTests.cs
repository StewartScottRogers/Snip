using static Snip.Csvkit.In2csv.UnitTests.Xls.XlsFixture;

namespace Snip.Csvkit.In2csv.UnitTests.Xls;

/// <summary>
/// <see cref="In2csv.Xls.XlsCompoundFile"/>: xlrd 2.0.2's <c>compdoc.py</c>, on whole and damaged files. Before the errors for
/// a long chain that loops and for an entry of an unknown kind, xlrd also prints its tables, which snip does not (ADR-0223).
/// </summary>
[TestClass]
public sealed class XlsCompoundFileTests
{
    private const int Directory = 1024;
    private const int WorkbookEntry = Directory + 128;

    private static readonly byte[] LongStream = Stream([CellFormat(0)], ("S", [Label(0, 0, "n"), .. Enumerable.Range(1, 300).Select(row => Number(row, 0, row))]));

    private static readonly byte[] LongBook = CompoundFile(LongStream);

    private static readonly string LongCsv = "n\n" + string.Concat(Enumerable.Range(1, 300).Select(row => $"{row}.0\n"));

    [TestMethod]
    public void Locate_ALongStream_IsReadFromItsOwnSectors() => XlsRun.Writes(LongCsv, LongBook);

    [TestMethod]
    public void Locate_AStreamInFragments_IsJoined()
    {
        byte[] swapped = Patch(Patch(LongBook, 2048, LongBook[2560..3072]), 2560, LongBook[2048..2560]);

        XlsRun.Writes(LongCsv, Patch(swapped, 512 + 8, [.. I32(4), .. I32(5), .. I32(3)]));
    }

    [TestMethod]
    public void Locate_AnotherCase_FindsTheStream() => XlsRun.Writes("S\n", CompoundFile(LongStream, "WORKBOOK"), "-n");

    [TestMethod]
    public void Constructor_AFileCutInASector_WarnsOnStandardOutput() =>
        XlsRun.Writes("WARNING *** file size (7169) not 512 + multiple of sector size (512)\nS\n", [.. LongBook, 0], "-n");

    [TestMethod]
    public void Constructor_PreposterousSizes_AreReplacedWithAWarning()
    {
        XlsRun.Writes("WARNING: sector size (2**21) is preposterous; assuming 512 and continuing ...\nData\nSecond\n", Patch(Book, 30, 21, 0), "-n");
        XlsRun.Writes("WARNING: short stream sector size (2**99) is preposterous; assuming 64 and continuing ...\nData\nSecond\n", Patch(Book, 32, 99, 0), "-n");
    }

    [TestMethod]
    public void Constructor_AMasterTableEntryPastTheEnd_IsSkippedWithOneWarning() => XlsRun.Writes(
        "WARNING *** File is truncated, or OLE2 MSAT is corrupt!!\nINFO: Trying to access sector 119 but only 5 available\nData\nSecond\n",
        Patch(Book, 80, [.. I32(0x77), .. I32(0x78)]),
        "-n");

    [TestMethod]
    [DataRow(-1, DisplayName = "A free sector")]
    [DataRow(0, DisplayName = "Sector 0")]
    public void Constructor_NoMasterTableChainMarkedAnotherWay_IsRead(int firstSector) => XlsRun.Writes("Data\nSecond\n", Patch(Book, 68, I32(firstSector)), "-n");

    [TestMethod]
    public void Constructor_AShortStreamContainerSmallerThanItsSize_Warns() =>
        XlsRun.Writes("WARNING *** OLE2 stream 'SSCS': expected size 8192, actual size 1024\nData\nSecond\n", Patch(Book, Directory + 120, I32(8192)), "-n");

    [TestMethod]
    public void Constructor_TooFewBytesForTheHeader_RaisesWhatPythonDoes()
    {
        XlsRun.Fails("CompDocError: Expected \"little-endian\" marker, found b''", Book[..20], options: "-n");
        XlsRun.Fails("error: unpack requires a buffer of 32 bytes", Book[..40], options: "-n");
        XlsRun.Fails("error: unpack requires a buffer of 436 bytes", Book[..300], "WARNING *** file size (300) not 512 + multiple of sector size (512)\n", "-n");
        XlsRun.Fails("CompDocError: Expected \"little-endian\" marker, found b'\\xff\\xfe'", Patch(Book, 28, 0xFF, 0xFE), options: "-n");
        XlsRun.Fails("ZeroDivisionError: division by zero", Patch(Book, 30, 2, 0, 2, 0), "@@@@ sec_size=4 short_sec_size=4\n", "-n");
    }

    [TestMethod]
    [DataRow(68, 0x77, "MSAT extension: accessing sector 119 but only 5 in file", DisplayName = "The master table's own chain past the end")]
    [DataRow(68, -16, "MSAT extension: invalid sector id: -16", DisplayName = "The master table's own chain at a negative sector")]
    [DataRow(80, -16, "MSAT: invalid sector id: -16", DisplayName = "A negative master table entry")]
    [DataRow(80, 0, "MSAT extension corruption: seen[0] == 2", DisplayName = "An allocation table sector named twice")]
    [DataRow(516, 1, "directory corruption: seen[1] == 3", DisplayName = "A directory chain that loops")]
    [DataRow(60, 0, "SSAT corruption: seen[0] == 2", DisplayName = "A short-sector table in another table's sector")]
    [DataRow(WorkbookEntry + 120, 65536, "'Workbook' stream length (65536 bytes) > file data size (2560 bytes)", DisplayName = "A stream longer than the file")]
    [DataRow(Directory + 120, -16, "OLE2 stream 'Workbook (from SSCS)': sector allocation table invalid entry (0)", DisplayName = "No short-sector table")]
    public void Constructor_ADamagedField_RaisesCompDocError(int position, int value, string message) =>
        XlsRun.Fails("CompDocError: " + message, Patch(Book, position, I32(value)), options: "-n");

    [TestMethod]
    [DataRow(516, -16, "AssertionError: ", DisplayName = "A directory chain that ends without an end mark")]
    [DataRow(516, 0x77, "IndexError: array index out of range", DisplayName = "A directory chain past the end")]
    [DataRow(48, -2, "IndexError: list index out of range", DisplayName = "No directory")]
    [DataRow(WorkbookEntry + 68, 99, "IndexError: list index out of range", DisplayName = "A link to an entry the directory does not hold")]
    [DataRow(WorkbookEntry + 68, 1, "RecursionError: maximum recursion depth exceeded", DisplayName = "An entry that is its own sibling")]
    [DataRow(64, 2, "AssertionError: ", DisplayName = "A short-sector table shorter than its count")]
    [DataRow(WorkbookEntry + 64, 0x02000000, "XLRDError: Can't find workbook in OLE2 compound document", DisplayName = "An entry with no name")]
    public void Constructor_ADamagedChainOrTree_RaisesWhatPythonDoes(int position, int value, string error) =>
        XlsRun.Fails(error, Patch(Book, position, I32(value)), options: "-n");

    [TestMethod]
    public void Constructor_AnEntryNameOfOddSize_IsNotUtf16() => XlsRun.Fails(
        "Your file is not \"utf-8-sig\" encoded. Please specify the correct encoding with the --encoding flag. Use the -v flag to see the complete error.",
        Patch(Book, WorkbookEntry + 64, 1, 0),
        options: "-n");

    [TestMethod]
    public void Constructor_ARootOfAnotherKind_FailsAnAssertion() => XlsRun.Fails("AssertionError: ", Patch(Book, Directory + 66, 1), options: "-n");

    [TestMethod]
    public void Constructor_NoShortStreams_WarnsThatTheirTableHasSectors() => XlsRun.Fails(
        "CompDocError: OLE2 stream 'Workbook (from SSCS)': sector allocation table invalid entry (0)",
        Patch(Book, Directory + 120, I32(0)),
        "WARNING *** OLE2 inconsistency: SSCS size is 0 but SSAT size is non-zero\n",
        "-n");

    [TestMethod]
    public void Constructor_ASectorTableThatStopsShort_RaisesIndexError()
    {
        byte[] padded = [.. LongBook, .. new byte[(200 * 512) - LongBook.Length]];

        XlsRun.Fails("CompDocError: OLE2 stream 'directory': sector allocation table invalid entry (150)", Patch(padded, 512 + 4, I32(150)), "", "-n");
        XlsRun.Fails("IndexError: list index out of range", Patch(padded, 512 + 8, I32(150)), "", "-n");
    }

    [TestMethod]
    [DataRow(WorkbookEntry + 120, 4352, "CompDocError: Workbook: size exceeds expected 4608 bytes; corrupt?", DisplayName = "A chain longer than the size")]
    [DataRow(WorkbookEntry + 120, 5633, "AssertionError: ", DisplayName = "A chain shorter than the size")]
    [DataRow(512 + 12, -1, "AssertionError: ", DisplayName = "A chain that ends in a free sector")]
    [DataRow(WorkbookEntry + 116, -2, "CompDocError: _locate_stream: start_sid (-2) is -ve", DisplayName = "No first sector")]
    [DataRow(512 + 12, 0x7F, "IndexError: array index out of range", DisplayName = "A chain past the end")]
    [DataRow(512 + 12, 2, "CompDocError: Workbook corruption: seen[2] == 7", DisplayName = "A chain that loops")]
    public void Locate_ADamagedLongStream_Raises(int position, int value, string error) =>
        XlsRun.Fails(error, Patch(LongBook, position, I32(value)), options: "-n");

    [TestMethod]
    [DataRow((byte)1, "Requested component is a 'storage'")]
    [DataRow((byte)3, "Requested stream is not a 'user stream'")]
    public void Locate_AnEntryThatIsNotAStream_RaisesCompDocError(byte kind, string message) =>
        XlsRun.Fails("CompDocError: " + message, Patch(Book, WorkbookEntry + 66, kind), options: "-n");

    [TestMethod]
    public void Locate_NoWorkbookOrBookStream_RaisesXlrdError()
    {
        XlsRun.Fails("XLRDError: Can't find workbook in OLE2 compound document", CompoundFile(LongStream, "Other"));
        XlsRun.Fails("XLRDError: Can't find workbook in OLE2 compound document", Patch(Book, WorkbookEntry + 120, I32(0)));
    }

    [TestMethod]
    public void Locate_AShortSectorChainThatLoops_EndsInAnErrorWhereXlrdNeverEnds() =>
        XlsRun.Fails("CompDocError: Workbook (from SSCS) corruption: the sector chain loops", Patch(Book, 1536, I32(0)), options: "-n");

    [TestMethod]
    [Timeout(20000, CooperativeCancellation = true)]
    public void Constructor_EntriesThatAllLinkToTheNextTwice_EndInAnErrorWhereXlrdTakesExponentialTime()
    {
        byte[][] entries =
        [
            DirectoryEntry("Root Entry", 5, 1, -2, 0),
            .. Enumerable.Range(1, 62).Select(number => DirectoryEntry("e", 2, -1, 0, 0, number + 1, number + 1)),
            DirectoryEntry("e", 2, -1, 0, 0),
        ];

        XlsRun.Fails("CompDocError: directory corruption: entries are linked more than once", FileWithDirectory(entries), options: "-n");
    }

    [TestMethod]
    public void Constructor_StoragesWithChildren_KeepsThemOutOfTheRoot()
    {
        byte[] file = FileWithDirectory(DirectoryEntry("Root Entry", 5, 1, -2, 0), DirectoryEntry("Store", 1, 2, 0, 0), DirectoryEntry("Workbook", 2, -1, 0, 0));

        XlsRun.Fails("XLRDError: Can't find workbook in OLE2 compound document", file);
    }

    [TestMethod]
    public void Locate_AnEntryNumberPastAByte_OverflowsAsXlrdsArrayDoes()
    {
        byte[][] entries = [DirectoryEntry("Root Entry", 5, 250, -2, 0), .. Enumerable.Repeat(DirectoryEntry("e", 2, -1, 0, 0), 249), DirectoryEntry("Workbook", 2, -1, 64, 4096)];

        XlsRun.Fails("OverflowError: unsigned byte integer is greater than maximum", [.. FileWithDirectory(entries), .. new byte[4096]], options: "-n");
    }

    [TestMethod]
    public void Constructor_AMasterTableWithAChainOfItsOwn_IsFollowedToItsEnd()
    {
        int extension = (LongBook.Length / 512) - 1;
        byte[] file = Patch([.. LongBook, .. Sector([.. Enumerable.Repeat(-1, 127), -2])], 68, [.. I32(extension), .. I32(1)]);

        XlsRun.Writes("S\n", file, "-n");
        XlsRun.Fails($"CompDocError: MSAT corruption: seen[{extension}] == 1", Patch(file, file.Length - 4, I32(extension)), options: "-n");
    }

    /// <summary>A file of an allocation table and a directory, four entries to a sector.</summary>
    private static byte[] FileWithDirectory(params byte[][] entries)
    {
        int sectors = (entries.Length + 3) / 4;
        byte[] directory = [.. entries.SelectMany(entry => entry), .. new byte[((sectors * 4) - entries.Length) * 128]];
        return [.. Header(-2, 0), .. Sector([-3, .. Enumerable.Range(1, sectors).Select(sector => sector == sectors ? -2 : sector + 1)]), .. directory];
    }
}
