using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.In2csv.UnitTests.Xls;
using Snip.SideEffects;

namespace Snip.Csvkit.In2csv.UnitTests;

/// <summary>
/// The files <c>--write-sheets</c> cannot create, or must not. The Linux answers were measured from csvkit 2.2.0's in2csv on the
/// same workbooks; Windows' from the C runtime's <c>_wopen</c>, which CPython calls there (ADR-0305).
/// </summary>
[TestClass]
public sealed class In2csvSheetFileTests
{
    private const string SheetCsv = "k\nv\n";
    private const int InvalidName = unchecked((int)0x8007007B);

    private string directory = string.Empty;

    [TestInitialize]
    public void CreateDirectory()
    {
        directory = Directory.CreateTempSubdirectory("snip-in2csv-").FullName;
        Directory.CreateDirectory(Path.Join(directory, "in"));
    }

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(directory, recursive: true);

    [TestMethod]
    public void Run_InputWithAnInvalidName_ExitsOneWithPythonsError()
    {
        (int exitCode, string output, string error) = RunOver(["q*.xlsx"], _ => throw new IOException("invalid", InvalidName), _ => new MemoryStream());

        Assert.AreEqual("OSError: [Errno 22] Invalid argument: 'q*.xlsx'\n", error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_SheetFileWithAnInvalidName_ExitsOneWithPythonsErrorAfterTheOutput()
    {
        (int exitCode, string output, string error) = RunOver(["--write-sheets", "-", "book.xls"], _ => new MemoryStream(Book("d")), _ => throw new IOException("invalid", InvalidName));

        Assert.AreEqual("OSError: [Errno 22] Invalid argument: 'book_0.csv'\n", error);
        Assert.AreEqual(SheetCsv, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_SheetFileThatIsDenied_ExitsOneWithPermissionError()
    {
        (int exitCode, string output, string error) = RunOver(["--write-sheets", "-", "book.xls"], _ => new MemoryStream(Book("d")), _ => throw new UnauthorizedAccessException());

        Assert.AreEqual("PermissionError: [Errno 13] Permission denied: 'book_0.csv'\n", error);
        Assert.AreEqual(SheetCsv, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_SecondSheetsFileIsDenied_KeepsTheFirstAndTriesNoMore()
    {
        List<string> asked = [];

        (int exitCode, _, string error) = RunOver(["--write-sheets", "-", "book.xls"], _ => new MemoryStream(Book("d")), path =>
        {
            asked.Add(path);
            return asked.Count == 2 ? throw new UnauthorizedAccessException() : new MemoryStream();
        });

        Assert.AreEqual("PermissionError: [Errno 13] Permission denied: 'book_1.csv'\n", error);
        CollectionAssert.AreEqual(new[] { "book_0.csv", "book_1.csv" }, asked);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow("a\n\u001b\u0001b", @"a\n\x1b\x01b", DisplayName = "Control characters")]
    [DataRow("a\u0085\u202Eb", @"a\x85\u202eb", DisplayName = "C1 and a direction override")]
    [DataRow("a/b", "a/b", DisplayName = "A directory that is not there")]
    public void Run_SheetNameInTheError_IsEscapedAsPythonsRepr(string sheetName, string expected)
    {
        (_, _, string error) = RunOver(["--write-sheets", "1", "--use-sheet-names", "book.xls"], _ => new MemoryStream(Book(sheetName)), _ => throw new DirectoryNotFoundException());

        Assert.AreEqual($"FileNotFoundError: [Errno 2] No such file or directory: 'book_{expected}.csv'\n", error);
    }

    [TestMethod]
    public void Run_SheetNameWithANul_IsAValueErrorAndCreatesNoFile()
    {
        List<string> asked = [];

        (int exitCode, _, string error) = RunOver(["--write-sheets", "1", "--use-sheet-names", "book.xls"], _ => new MemoryStream(Book("a\0b")), path =>
        {
            asked.Add(path);
            return new MemoryStream();
        });

        Assert.AreEqual($"ValueError: {In2csvFiles.EmbeddedNullMessage(OperatingSystem.IsWindows())}\n", error);
        Assert.IsEmpty(asked);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow(true, "embedded null character")]
    [DataRow(false, "embedded null byte")]
    public void EmbeddedNullMessage_Platform_IsCPythons(bool isWindows, string expected)
    {
        Assert.AreEqual(expected, In2csvFiles.EmbeddedNullMessage(isWindows));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_SheetNameThatLeavesTheFolder_FailsOffWindowsWhereItsDirectoryIsMissing()
    {
        (int exitCode, string error) = RunOnDisk("x/../../escaped");

        Assert.AreEqual($"FileNotFoundError: [Errno 2] No such file or directory: '{directory}/in/book_x/../../escaped.csv'\n", error);
        Assert.AreEqual(1, exitCode);
        CollectionAssert.AreEquivalent(new[] { "in/book.xls", "in/book_Data.csv" }, FilesOnDisk());
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_SheetNameThatLeavesTheFolder_LeavesItOnWindowsAsOpenDoes()
    {
        (int exitCode, string error) = RunOnDisk("x/../../escaped");

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
        CollectionAssert.AreEquivalent(new[] { "escaped.csv", "in/book.xls", "in/book_Data.csv", "in/book_Last.csv" }, FilesOnDisk());
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_DirectoryWhereTheSecondSheetGoes_IsADirectoryErrorOffWindows()
    {
        Directory.CreateDirectory(Path.Join(directory, "in", "book_d.csv"));

        (int exitCode, string error) = RunOnDisk("d");

        Assert.AreEqual($"IsADirectoryError: [Errno 21] Is a directory: '{directory}/in/book_d.csv'\n", error);
        Assert.AreEqual(1, exitCode);
        CollectionAssert.AreEquivalent(new[] { "in/book.xls", "in/book_Data.csv" }, FilesOnDisk());
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_DirectoryWhereTheSecondSheetGoes_IsPermissionErrorOnWindows()
    {
        Directory.CreateDirectory(Path.Join(directory, "in", "book_d.csv"));

        (int exitCode, string error) = RunOnDisk("d");

        Assert.AreEqual($"PermissionError: [Errno 13] Permission denied: {PythonStrings.Repr(Path.Join(directory, "in", "book_d.csv"))}\n", error);
        Assert.AreEqual(1, exitCode);
        CollectionAssert.AreEquivalent(new[] { "in/book.xls", "in/book_Data.csv" }, FilesOnDisk());
    }

    [TestMethod]
    public void Run_SheetFileAnotherReaderAndWriterHasOpen_IsWritten()
    {
        string path = Path.Join(directory, "in", "book_d.csv");
        using FileStream other = new(path, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite);

        (int exitCode, string error) = RunOnDisk("d");

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
        using StreamReader reader = new(other);
        Assert.AreEqual(SheetCsv.Replace("\n", Environment.NewLine, StringComparison.Ordinal), reader.ReadToEnd());
    }

    [TestMethod]
    public void Run_WhereFilesMayNotBeWritten_IsRefusedAndKeepsTheFileThatWasThere()
    {
        string existing = Path.Join(directory, "in", "book_Data.csv");
        File.WriteAllText(existing, "kept");
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => RunOnDisk("x/../../escaped"));

        Assert.AreEqual("kept", File.ReadAllText(existing));
        CollectionAssert.AreEquivalent(new[] { "in/book.xls", "in/book_Data.csv" }, FilesOnDisk());
    }

    /// <summary>A workbook of the sheets <c>Data</c>, the one named and <c>Last</c>, each holding <see cref="SheetCsv"/>.</summary>
    private static byte[] Book(string secondSheet)
    {
        byte[][] records = [XlsFixture.Label(0, 0, "k"), XlsFixture.Label(1, 0, "v")];
        return XlsFixture.CompoundFile(XlsFixture.Stream([XlsFixture.CellFormat(0), XlsFixture.CellFormat(14)], ("Data", records), (secondSheet, records), ("Last", records)));
    }

    private static (int ExitCode, string Output, string Error) RunOver(string[] arguments, Func<string, Stream> openFile, Func<string, Stream> createFile)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = In2csvTool.Run(arguments, TextReader.Null, output, error, new CsvkitToolEnvironment(_ => null, false, false, 0, openFile), createFile: createFile);
        return (exitCode, output.ToString(), error.ToString());
    }

    private (int ExitCode, string Error) RunOnDisk(string secondSheet)
    {
        string book = Path.Join(directory, "in", "book.xls");
        File.WriteAllBytes(book, Book(secondSheet));
        using StringWriter error = new();
        int exitCode = In2csvTool.Run(["--write-sheets", "-", "--use-sheet-names", book], TextReader.Null, TextWriter.Null, error);
        return (exitCode, error.ToString());
    }

    private string[] FilesOnDisk() =>
        [.. Directory.GetFiles(directory, "*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(directory, path).Replace('\\', '/'))];
}
