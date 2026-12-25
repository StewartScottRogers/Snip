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

        JsonImportOutcome outcome = JsonAnalysisFile.Read(path, windows: false);

        Assert.AreEqual(6301L, outcome.Root!.ApparentSize);
    }

    [TestMethod]
    [DataRow(true, "The system cannot find the file specified.")]
    [DataRow(false, "no such file or directory")]
    public void Read_MissingFile_GivesOpeningMessage(bool windows, string reason)
    {
        string path = Path.Join(_directory, "missing.json");

        JsonImportOutcome outcome = JsonAnalysisFile.Read(path, windows);

        Assert.AreEqual(($"opening input file: open {path}: {reason}", (DiskDirectory?)null), (outcome.ErrorMessage, outcome.Root));
        Assert.IsFalse(outcome.IsOpened);
    }

    [TestMethod]
    [DataRow(true, "The system cannot find the path specified.")]
    [DataRow(false, "no such file or directory")]
    public void Read_MissingDirectory_GivesOpeningMessage(bool windows, string reason)
    {
        string path = Path.Join(_directory, "nodir", "x.json");

        JsonImportOutcome outcome = JsonAnalysisFile.Read(path, windows);

        Assert.AreEqual($"opening input file: open {path}: {reason}", outcome.ErrorMessage);
    }

    [TestMethod]
    [DataRow(true, "Incorrect function.")]
    [DataRow(false, "is a directory")]
    public void Read_Directory_GivesReadingMessage(bool windows, string reason)
    {
        JsonImportOutcome outcome = JsonAnalysisFile.Read(_directory, windows);

        Assert.AreEqual($"reading analysis: read {_directory}: {reason}", outcome.ErrorMessage);
        Assert.IsTrue(outcome.IsOpened);
    }

    [TestMethod]
    [DataRow(true, "Access is denied.")]
    [DataRow(false, "permission denied")]
    public void Read_DeniedFile_GivesOpeningMessage(bool windows, string reason)
    {
        JsonImportOutcome outcome = JsonAnalysisFile.Read("e.json", windows, _ => throw new UnauthorizedAccessException(), _ => false);

        Assert.AreEqual($"opening input file: open e.json: {reason}", outcome.ErrorMessage);
    }

    [TestMethod]
    [DataRow(" ", true, "The system cannot find the path specified.")]
    [DataRow("a\0b", true, "invalid argument")]
    [DataRow("a\0b", false, "invalid argument")]
    public void Read_PathNoFileCanHave_GivesOpeningMessage(string path, bool windows, string reason)
    {
        JsonImportOutcome outcome = JsonAnalysisFile.Read(path, windows);

        Assert.AreEqual($"opening input file: open {path}: {reason}", outcome.ErrorMessage);
        Assert.IsFalse(outcome.IsOpened);
    }

    [TestMethod]
    public void Read_MalformedFile_GivesReadingMessage()
    {
        JsonImportOutcome outcome = JsonAnalysisFile.Read("e.json", windows: false, _ => "xyz"u8.ToArray(), _ => false);

        Assert.AreEqual("reading analysis: invalid character 'x' looking for beginning of value", outcome.ErrorMessage);
    }

    [TestMethod]
    public void Read_Null_Throws() => Assert.ThrowsExactly<ArgumentNullException>(() => JsonAnalysisFile.Read(null!, windows: false));
}
