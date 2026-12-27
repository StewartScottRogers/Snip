namespace Snip.Ripgrep.Selecting;

/// <summary>
/// Windows drops a space or a dot from the end of a name it is given, so <c>e </c> opens <c>e</c> unless it is listed as <c>e \*</c>.
/// The expected answers were measured on rg 16.0.0.
/// </summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class NamesEndingInASpaceOrADotTests : IDisposable
{
    // Only behind \\?\ is each name written, and deleted, as it stands.
    private const string Exact = @"\\?\";

    private readonly RipgrepFixture fixture = new();
    private readonly string tree;

    public NamesEndingInASpaceOrADotTests()
    {
        tree = Path.Join(fixture.Root, "exact");
        Write(@"e\one", "found\n");
        Write(@"e \two", "found two\n");
        Write(@"e \.ignore", "hidden\n");
        Write(@"e \hidden", "found\n");
        Write("b", "bbb\n");
        Write("b ", string.Empty);
        fixture.Environment = fixture.Environment with { WorkingDirectory = tree };
    }

    public void Dispose()
    {
        Directory.Delete(Exact + tree, recursive: true);
        fixture.Dispose();
    }

    [TestMethod]
    [DataRow("e ")]
    [DataRow(@"e \")]
    public void Files_FolderEndingInASpace_ListsItsOwnAndReadsItsIgnoreFile(string folder)
    {
        RunResult result = fixture.Run(["--files", folder]);

        Assert.AreEqual(0, result.ExitCode, result.Error);
        Assert.AreEqual(Path.Join(folder, "two") + "\n", result.Output);
    }

    [TestMethod]
    public void Search_WalkFindsAFolderEndingInASpace_SearchesItsFiles()
    {
        RunResult result = fixture.Run(["--sort", "path", "two", "."]);

        Assert.AreEqual(0, result.ExitCode, result.Error);
        Assert.AreEqual(@".\e \two:found two" + "\n", result.Output);
    }

    [TestMethod]
    public void Files_MaximumSize_IsThatOfTheNameItsFolderLists()
    {
        RunResult result = fixture.Run(["--files", "--sort", "path", "--max-filesize", "1", "."]);

        Assert.AreEqual(".\\b \n", result.Output, result.Error);
    }

    private void Write(string path, string contents)
    {
        string full = Exact + Path.Join(tree, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)! + @"\");
        File.WriteAllText(full, contents);
    }
}
