using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary><c>-f FILE</c>: gdu 6.0.0's messages, measured on Windows, for a file it could not open or read, and the tree of one it could.</summary>
[TestClass]
public sealed class JsonAnalysisFileTests
{
    private string _directory = string.Empty;

    [TestInitialize]
    public void CreateDirectory() => _directory = Directory.CreateTempSubdirectory("snip-gdu-json-").FullName;

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    public void Read_ExportFile_GivesTheTree()
    {
        string path = Path.Join(_directory, "out.json");
        File.WriteAllText(path, JsonFixtures.FixtureTExport);

        JsonImportOutcome outcome = JsonAnalysisFile.Open(path, windows: false).Read();

        Assert.AreEqual(6301L, outcome.Root!.ApparentSize);
    }

    [TestMethod]
    [DataRow(true, "The system cannot find the file specified.")]
    [DataRow(false, "no such file or directory")]
    public void Read_MissingFile_GivesOpeningMessage(bool windows, string reason)
    {
        string path = Path.Join(_directory, "missing.json");

        JsonAnalysisInput input = JsonAnalysisFile.Open(path, windows);
        JsonImportOutcome outcome = input.Read();

        Assert.AreEqual(($"opening input file: open {path}: {reason}", (DiskDirectory?)null), (outcome.ErrorMessage, outcome.Root));
        Assert.IsFalse(input.IsOpened);
    }

    [TestMethod]
    [DataRow(true, "The system cannot find the path specified.")]
    [DataRow(false, "no such file or directory")]
    public void Read_MissingDirectory_GivesOpeningMessage(bool windows, string reason)
    {
        string path = Path.Join(_directory, "nodir", "x.json");

        JsonAnalysisInput input = JsonAnalysisFile.Open(path, windows);
        JsonImportOutcome outcome = input.Read();

        Assert.AreEqual($"opening input file: open {path}: {reason}", outcome.ErrorMessage);
    }

    [TestMethod]
    [DataRow(true, "Incorrect function.")]
    [DataRow(false, "is a directory")]
    public void Read_Directory_GivesReadingMessage(bool windows, string reason)
    {
        JsonAnalysisInput input = JsonAnalysisFile.Open(_directory, windows);
        JsonImportOutcome outcome = input.Read();

        Assert.AreEqual($"reading analysis: read {_directory}: {reason}", outcome.ErrorMessage);
        Assert.IsTrue(input.IsOpened);
    }

    [TestMethod]
    [DataRow(true, "Access is denied.")]
    [DataRow(false, "permission denied")]
    public void Read_DeniedFile_GivesOpeningMessage(bool windows, string reason)
    {
        JsonImportOutcome outcome = JsonAnalysisFile.Open("e.json", windows, _ => throw new UnauthorizedAccessException(), _ => false).Read();

        Assert.AreEqual($"opening input file: open e.json: {reason}", outcome.ErrorMessage);
    }

    [TestMethod]
    [DataRow(" ", true, "The system cannot find the path specified.")]
    [DataRow("a\0b", true, "invalid argument")]
    [DataRow("a\0b", false, "invalid argument")]
    public void Read_PathNoFileCanHave_GivesOpeningMessage(string path, bool windows, string reason)
    {
        JsonAnalysisInput input = JsonAnalysisFile.Open(path, windows);
        JsonImportOutcome outcome = input.Read();

        Assert.AreEqual($"opening input file: open {path}: {reason}", outcome.ErrorMessage);
        Assert.IsFalse(input.IsOpened);
    }

    [TestMethod]
    public void Read_MalformedFile_GivesReadingMessage()
    {
        JsonImportOutcome outcome = JsonAnalysisFile.Open("e.json", windows: false, _ => new MemoryStream("xyz"u8.ToArray()), _ => false).Read();

        Assert.AreEqual("reading analysis: invalid character 'x' looking for beginning of value", outcome.ErrorMessage);
    }

    [TestMethod]
    public void Read_ByteOrderMark_IsACharacterOfTheText()
    {
        JsonImportOutcome outcome = JsonAnalysisFile.Open("e.json", windows: false, _ => new MemoryStream([0xEF, 0xBB, 0xBF, (byte)'[']), _ => false).Read();

        StringAssert.StartsWith(outcome.ErrorMessage, "reading analysis: invalid character '\\ufeff'");
    }

    [TestMethod]
    public void Read_FileThatFailsWhenItIsOpen_GivesReadingMessage()
    {
        using FailingStream file = new();

        JsonAnalysisInput input = JsonAnalysisFile.Open("e.json", windows: false, _ => file, _ => false);

        Assert.IsTrue(input.IsOpened);
        Assert.AreEqual("reading analysis: read e.json: gone", input.Read().ErrorMessage);
    }

    [TestMethod]
    public void Read_Null_Throws() => Assert.ThrowsExactly<ArgumentNullException>(() => JsonAnalysisFile.Open(null!, windows: false));

    private sealed class FailingStream : MemoryStream
    {
        public override int Read(Span<byte> buffer) => throw new IOException("gone");

        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("gone");
    }
}
