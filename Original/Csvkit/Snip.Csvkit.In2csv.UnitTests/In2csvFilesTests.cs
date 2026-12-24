using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.In2csv.UnitTests;

/// <summary>Python's <c>open(path, 'rb')</c> errors and <c>os.path.splitext</c>.</summary>
[TestClass]
public sealed class In2csvFilesTests
{
    [TestMethod]
    [DataRow("FileNotFound", "FileNotFoundError: [Errno 2] No such file or directory: 'a.dbf'")]
    [DataRow("DirectoryNotFound", "FileNotFoundError: [Errno 2] No such file or directory: 'a.dbf'")]
    [DataRow("Argument", "FileNotFoundError: [Errno 2] No such file or directory: 'a.dbf'")]
    [DataRow("Unauthorized", "PermissionError: [Errno 13] Permission denied: 'a.dbf'")]
    public void ReadAllBytes_OpenFails_RaisesPythonsError(string failure, string expected)
    {
        Exception error = failure switch
        {
            "FileNotFound" => new FileNotFoundException(),
            "DirectoryNotFound" => new DirectoryNotFoundException(),
            "Argument" => new ArgumentException("The path is empty."),
            _ => new UnauthorizedAccessException(),
        };

        PythonException raised = Assert.ThrowsExactly<PythonException>(() => In2csvFiles.ReadAllBytes("a.dbf", _ => throw error));

        Assert.AreEqual(expected, $"{raised.TypeName}: {raised.Message}");
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void ReadAllBytes_DirectoryOffWindows_RaisesIsADirectoryError()
    {
        string directory = Directory.CreateTempSubdirectory("snip-in2csv-").FullName;
        try
        {
            PythonException raised = Assert.ThrowsExactly<PythonException>(() => In2csvFiles.ReadAllBytes(directory, _ => throw new UnauthorizedAccessException()));

            Assert.AreEqual("IsADirectoryError", raised.TypeName);
        }
        finally
        {
            Directory.Delete(directory);
        }
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ReadAllBytes_DirectoryOnWindows_RaisesPermissionError()
    {
        string directory = Directory.CreateTempSubdirectory("snip-in2csv-").FullName;
        try
        {
            PythonException raised = Assert.ThrowsExactly<PythonException>(() => In2csvFiles.ReadAllBytes(directory, File.OpenRead));

            Assert.AreEqual("PermissionError", raised.TypeName);
        }
        finally
        {
            Directory.Delete(directory);
        }
    }

    [TestMethod]
    public void ReadIfPresent_File_IsItsBytesOrNull()
    {
        CollectionAssert.AreEqual(new byte[] { 1 }, In2csvFiles.ReadIfPresent("a", _ => new MemoryStream([1])));
        Assert.IsNull(In2csvFiles.ReadIfPresent("a", _ => throw new FileNotFoundException()));
        Assert.ThrowsExactly<PythonException>(() => In2csvFiles.ReadIfPresent("a", _ => throw new UnauthorizedAccessException()));
    }

    [TestMethod]
    [DataRow("dir/book.xlsx", "dir/book")]
    [DataRow("a.b/book", "a.b/book", DisplayName = "A dot in the folder only")]
    [DataRow(".hidden", ".hidden", DisplayName = "A leading dot")]
    [DataRow("..x", "..x", DisplayName = "Only leading dots before the extension")]
    [DataRow("a.tar.gz", "a.tar")]
    [DataRow("stdin", "stdin")]
    public void WithoutExtension_Path_IsSplitextsRoot(string path, string expected)
    {
        Assert.AreEqual(expected, In2csvFiles.WithoutExtension(path));
    }
}
