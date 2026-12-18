namespace Snip.Gdu;

[TestClass]
public sealed class GduOutputFileTests
{
    [TestMethod]
    public void CheckWritable_ExistingOrNewFileInAnExistingDirectory_IsNullAndChangesNothing()
    {
        string directory = Directory.CreateTempSubdirectory("snip-gdu-output-").FullName;
        try
        {
            string existing = Path.Join(directory, "old.json");
            File.WriteAllText(existing, "kept");
            GduOutputFile output = new(windows: false);

            Assert.IsNull(output.CheckWritable(existing));
            Assert.IsNull(output.CheckWritable(Path.Join(directory, "new.json")));
            Assert.AreEqual("kept", File.ReadAllText(existing));
            CollectionAssert.AreEqual(new[] { existing }, Directory.GetFiles(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    [DataRow(true, "The system cannot find the path specified.")]
    [DataRow(false, "no such file or directory")]
    public void CheckWritable_MissingDirectory_IsGdusOpeningOutputFileError(bool windows, string reason)
    {
        string directory = Path.Join(Path.GetTempPath(), "snip-gdu-missing-" + Guid.NewGuid().ToString("N"));

        string? error = new GduOutputFile(windows).CheckWritable(Path.Join(directory, "out.json"));

        StringAssert.StartsWith(error, $"opening output file: open {Path.Join(directory, ".out.json.")}");
        StringAssert.EndsWith(error, $".tmp: {reason}");
    }

    [TestMethod]
    public void Write_Text_IsTheFilesWholeContent()
    {
        string path = Path.Join(Path.GetTempPath(), "snip-gdu-write-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            GduOutputFile.Write(path, "[1]\n");

            Assert.AreEqual("[1]\n", File.ReadAllText(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void IsFileFailure_Exception_IsTrueOnlyForTheFileSystemRefusing()
    {
        Assert.IsTrue(GduOutputFile.IsFileFailure(new IOException()));
        Assert.IsTrue(GduOutputFile.IsFileFailure(new UnauthorizedAccessException()));
        Assert.IsFalse(GduOutputFile.IsFileFailure(new InvalidOperationException()));
    }
}
