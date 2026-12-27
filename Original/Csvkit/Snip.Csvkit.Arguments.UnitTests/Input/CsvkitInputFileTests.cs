using System.IO.Compression;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.UnitTests.Input.Decompression;
using Snip.Decompression.UnitTests;

namespace Snip.Csvkit.Arguments.UnitTests.Input;

/// <summary><c>_open_input_file</c> and <c>LazyFile</c> (csvkit 2.2.0 <c>csvkit/cli.py</c> lines 32-70 and 268-294).</summary>
[TestClass]
public sealed class CsvkitInputFileTests
{
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("-")]
    public void Open_NoPathOrDash_ReadsStandardInputSplitOnlyAtNewlines(string? path)
    {
        CsvkitInputFile file = CsvkitInputFile.Open(path, "utf-8", new StringReader("a\r\nb\rc\0\nd"), Unopenable);

        Assert.IsTrue(file.IsStandardInput);
        Assert.IsNull(file.Path);
        CollectionAssert.AreEqual(new[] { "a\r\n", "b\rc\0\n", "d" }, file.Lines.ToArray());
    }

    [TestMethod]
    public void Lines_File_TranslatesNewlinesAndRemovesNulCharacters()
    {
        CsvkitInputFile file = CsvkitInputFile.Open("in.csv", "utf-8-sig", TextReader.Null, Files("in.csv", "\uFEFFa\r\nb\0\rc\n"u8.ToArray()));

        Assert.IsFalse(file.IsStandardInput);
        Assert.AreEqual("in.csv", file.Path);
        CollectionAssert.AreEqual(new[] { "a\n", "b\n", "c\n" }, file.Lines.ToArray());
    }

    [TestMethod]
    public void Open_File_OpensNothingUntilTheLinesAreRead()
    {
        CsvkitInputFile file = CsvkitInputFile.Open("missing.csv", "utf-8", TextReader.Null, Unopenable);

        IEnumerable<string> lines = file.Lines;

        PythonException error = Assert.ThrowsExactly<PythonException>(() => lines.ToArray());
        Assert.AreEqual("FileNotFoundError", error.TypeName);
        Assert.AreEqual("[Errno 2] No such file or directory: 'missing.csv'", error.Message);
    }

    [TestMethod]
    public void Lines_MissingDirectory_IsFileNotFoundError()
    {
        CsvkitInputFile file = CsvkitInputFile.Open("no/such.csv", "utf-8", TextReader.Null, _ => throw new DirectoryNotFoundException());

        Assert.AreEqual("FileNotFoundError", Assert.ThrowsExactly<PythonException>(() => file.Lines.ToArray()).TypeName);
    }

    [TestMethod]
    public void Lines_AccessDenied_IsPermissionError()
    {
        CsvkitInputFile file = CsvkitInputFile.Open("locked.csv", "utf-8", TextReader.Null, _ => throw new UnauthorizedAccessException());

        PythonException error = Assert.ThrowsExactly<PythonException>(() => file.Lines.ToArray());

        Assert.AreEqual("PermissionError", error.TypeName);
        Assert.AreEqual("[Errno 13] Permission denied: 'locked.csv'", error.Message);
    }

    [TestMethod]
    public void Lines_NameHoldingNul_IsPythonsValueError()
    {
        CsvkitInputFile file = CsvkitInputFile.Open("a\0b", "utf-8", TextReader.Null, PythonFileOpening.OpenForReading);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => file.Lines.ToArray());

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual(OperatingSystem.IsWindows() ? "embedded null character" : "embedded null byte", error.Message);
    }

    /// <summary>.NET refuses a blank name on Windows with <see cref="ArgumentException"/>; <c>_wopen</c> gives it errno 2 (ADR-0300).</summary>
    [TestMethod]
    public void Lines_BlankName_IsFileNotFoundError()
    {
        CsvkitInputFile file = CsvkitInputFile.Open(" ", "utf-8", TextReader.Null, _ => throw new ArgumentException("The path is empty."));

        PythonException error = Assert.ThrowsExactly<PythonException>(() => file.Lines.ToArray());

        Assert.AreEqual("FileNotFoundError", error.TypeName);
        Assert.AreEqual("[Errno 2] No such file or directory: ' '", error.Message);
    }

    [TestMethod]
    [DataRow(123, "OSError", "[Errno 22] Invalid argument: 'q*.csv'", DisplayName = "An invalid name")]
    [DataRow(32, "PermissionError", "[Errno 13] Permission denied: 'q*.csv'", DisplayName = "A sharing violation")]
    public void Lines_WindowsCannotOpenTheName_IsPythonsOSError(int windowsError, string typeName, string message)
    {
        CsvkitInputFile file = CsvkitInputFile.Open("q*.csv", "utf-8", TextReader.Null, _ => throw new IOException("The system's text", unchecked((int)0x80070000) | windowsError));

        PythonException error = Assert.ThrowsExactly<PythonException>(() => file.Lines.ToArray());

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void Lines_Directory_IsThePlatformsError()
    {
        string directory = Directory.CreateTempSubdirectory("snip-csvkit-input-").FullName;
        try
        {
            CsvkitInputFile file = CsvkitInputFile.Open(directory, "utf-8", TextReader.Null, _ => throw new UnauthorizedAccessException());

            PythonException error = Assert.ThrowsExactly<PythonException>(() => file.Lines.ToArray());

            Assert.AreEqual(OperatingSystem.IsWindows() ? "PermissionError" : "IsADirectoryError", error.TypeName);
            StringAssert.StartsWith(error.Message, OperatingSystem.IsWindows() ? "[Errno 13] Permission denied: " : "[Errno 21] Is a directory: ", StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory);
        }
    }

    [TestMethod]
    public void Lines_GzipFile_IsDecompressed()
    {
        using MemoryStream compressed = new();
        using (GZipStream gzip = new(compressed, CompressionMode.Compress, leaveOpen: true))
        {
            gzip.Write("a,b\n1,2\n"u8);
        }

        CsvkitInputFile file = CsvkitInputFile.Open("in.csv.gz", "utf-8", TextReader.Null, Files("in.csv.gz", compressed.ToArray()));

        CollectionAssert.AreEqual(new[] { "a,b\n", "1,2\n" }, file.Lines.ToArray());
    }

    [TestMethod]
    public void Lines_EmptyGzipFile_HasNoLines()
    {
        CsvkitInputFile file = CsvkitInputFile.Open("in.gz", "utf-8", TextReader.Null, Files("in.gz", []));

        Assert.IsEmpty(file.Lines.ToArray());
    }

    [TestMethod]
    [DataRow(new byte[] { 0x61, 0x62, 0x63 }, "Not a gzipped file (b'ab')")]
    [DataRow(new byte[] { 0x27 }, "Not a gzipped file (b\"'\")")]
    [DataRow(new byte[] { 0x1F, 0x5C }, "Not a gzipped file (b'\\x1f\\\\')")]
    public void Lines_GzipExtensionOnOtherData_IsBadGzipFile(byte[] bytes, string message)
    {
        CsvkitInputFile file = CsvkitInputFile.Open("in.gz", "utf-8", TextReader.Null, Files("in.gz", bytes));

        PythonException error = Assert.ThrowsExactly<PythonException>(() => file.Lines.ToArray());

        Assert.AreEqual("gzip.BadGzipFile", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void Lines_CorruptGzipBody_IsZlibError()
    {
        CsvkitInputFile file = CsvkitInputFile.Open("in.gz", "utf-8", TextReader.Null, Files("in.gz", [0x1F, 0x8B, 0x08, 0, 0, 0, 0, 0, 0, 0, 0xFF]));

        Assert.AreEqual("zlib.error", Assert.ThrowsExactly<PythonException>(() => file.Lines.ToArray()).TypeName);
    }

    [TestMethod]
    public void Lines_Bzip2File_IsDecompressedStreamAfterStream()
    {
        byte[] stream = CompressedFixtures.SmallBzip2;

        CollectionAssert.AreEqual(new[] { "a,b\n", "1,2\n" }, ReadLines("in.csv.bz2", stream));
        CollectionAssert.AreEqual(new[] { "a,b\n", "1,2\n", "a,b\n", "1,2\n" }, ReadLines("in.csv.bz2", [.. stream, .. stream]));
    }

    [TestMethod]
    public void Lines_XzFile_IsDecompressedStreamAfterStream()
    {
        byte[] stream = CompressedFixtures.SmallXzWithCrc64;

        CollectionAssert.AreEqual(new[] { "a,b\n", "1,2\n" }, ReadLines("in.csv.xz", stream));
        CollectionAssert.AreEqual(new[] { "a,b\n", "1,2\n", "a,b\n", "1,2\n" }, ReadLines("in.csv.xz", [.. stream, .. stream]));
    }

    [TestMethod]
    public void Lines_CorruptBzip2OrXzFile_IsPythonsErrorForTheFormat()
    {
        byte[] corruptXz = [.. CompressedFixtures.SmallXzWithCrc64];
        corruptXz[30] ^= 1;

        PythonErrorAssert.IsInvalidBzip2(() => ReadLines("in.bz2", "a,b\n1,2\n"u8.ToArray()));
        PythonErrorAssert.IsUnsupportedLzmaFormat(() => ReadLines("in.xz", "a,b\n1,2\n"u8.ToArray()));
        PythonErrorAssert.IsCorruptLzma(() => ReadLines("in.xz", corruptXz));
    }

    [TestMethod]
    public void Lines_TruncatedOrEmptyBzip2OrXzFile_IsEofError()
    {
        PythonErrorAssert.IsTruncated(() => ReadLines("in.bz2", CompressedFixtures.SmallBzip2[..^1]));
        PythonErrorAssert.IsTruncated(() => ReadLines("in.xz", CompressedFixtures.SmallXzWithCrc64[..^1]));
        PythonErrorAssert.IsTruncated(() => ReadLines("in.bz2", []));
        PythonErrorAssert.IsTruncated(() => ReadLines("in.xz", []));
    }

    [TestMethod]
    public void Lines_ZstandardExtension_IsReadAsPlainText()
    {
        // zstandard is an optional extra (setup.py extras_require), absent from a plain install.
        CsvkitInputFile file = CsvkitInputFile.Open("in.zst", "utf-8", TextReader.Null, Files("in.zst", "a\n"u8.ToArray()));

        CollectionAssert.AreEqual(new[] { "a\n" }, file.Lines.ToArray());
    }

    [TestMethod]
    public void Lines_BytesNotInTheEncoding_RaiseDecoderFallbackException()
    {
        CsvkitInputFile file = CsvkitInputFile.Open("in.csv", "utf-8", TextReader.Null, Files("in.csv", [0xFF]));

        Assert.ThrowsExactly<DecoderFallbackException>(() => file.Lines.ToArray());
    }

    [TestMethod]
    [DataRow("a.csv", ".csv")]
    [DataRow("dir.d/a.tar.gz", ".gz")]
    [DataRow("dir.d/noext", "")]
    [DataRow(".gz", "")]
    [DataRow("..x.gz", ".gz")]
    [DataRow("a.", ".")]
    public void Extension_Path_IsSplitextsExtension(string path, string expected)
    {
        Assert.AreEqual(expected, CsvkitInputFile.Extension(path));
    }

    [TestMethod]
    public void SplitAfterNewlines_Text_KeepsEachEnding()
    {
        CollectionAssert.AreEqual(new[] { "a\n", "\n", "b" }, CsvkitInputFile.SplitAfterNewlines("a\n\nb").ToArray());
        Assert.IsEmpty(CsvkitInputFile.SplitAfterNewlines(string.Empty));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("-")]
    public void Open_StandardInputWithAnUnknownEncoding_RaisesLookupErrorAtOnce(string? path)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => CsvkitInputFile.Open(path, "bogus", TextReader.Null, Unopenable));

        Assert.AreEqual("unknown encoding: bogus", error.Message);
    }

    [TestMethod]
    [DataRow("latin-1", new byte[] { 0x61, 0x0D, 0x0A, 0xE9, 0x00 }, "a\r\n|\u00E9\0")]
    [DataRow("utf-8-sig", new byte[] { 0xEF, 0xBB, 0xBF, 0x61, 0x0A }, "a\n")]
    public void Open_Utf8StreamReaderOnStandardInput_DecodesItsBytesAndKeepsThem(string encoding, byte[] bytes, string expected)
    {
        using StreamReader standardInput = new(new MemoryStream(bytes), new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false);
        CsvkitInputFile input = CsvkitInputFile.Open(null, encoding, standardInput, Unopenable);

        Assert.IsNull(input.BufferBytes);
        Assert.AreEqual(expected, string.Join('|', input.Lines));
        CollectionAssert.AreEqual(bytes, input.BufferBytes);
    }

    [TestMethod]
    public void Open_Utf8StreamReaderWithBytesNotInTheEncoding_RaisesUnicodeDecodeError()
    {
        using StreamReader standardInput = new(new MemoryStream([0xE9]), new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false);
        CsvkitInputFile input = CsvkitInputFile.Open("-", "utf-8", standardInput, Unopenable);

        Assert.ThrowsExactly<DecoderFallbackException>(() => input.Lines.Count());
    }

    [TestMethod]
    public void Open_ReaderOfAnotherEncoding_TakesItsTextAsItIs()
    {
        using StreamReader standardInput = new(new MemoryStream([0xE9]), Encoding.Latin1);
        CsvkitInputFile input = CsvkitInputFile.Open(null, "utf-8", standardInput, Unopenable);

        Assert.AreEqual("\u00E9", string.Concat(input.Lines));
        Assert.IsNull(input.BufferBytes);
    }

    private static string[] ReadLines(string path, byte[] bytes) => [.. CsvkitInputFile.Open(path, "utf-8", TextReader.Null, Files(path, bytes)).Lines];

    private static Stream Unopenable(string path) => throw new FileNotFoundException(path);

    private static Func<string, Stream> Files(string name, byte[] bytes) =>
        path => path == name ? new MemoryStream(bytes) : throw new FileNotFoundException(path);
}
