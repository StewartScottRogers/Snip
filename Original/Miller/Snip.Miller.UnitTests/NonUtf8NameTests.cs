using Snip.Command.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>
/// A name that is not UTF-8, read from a <c>--files</c> list, an <c>-s</c> argument file or a record, off Windows: .NET would reach the file
/// named with U+FFFD in its place, so the run fails and that file stays as it was (ADR-0481). Each test has only that other file on the disk.
/// The disk is the real one as it is outside Windows, so these say the same on every system.
/// </summary>
[TestClass]
public sealed class NonUtf8NameTests
{
    private const string Original = "a=2\n";

    private string directory = string.Empty;

    /// <summary>The file whose name holds a real U+FFFD.</summary>
    private string Neighbour => Path.Combine(this.directory, "bad\uFFFD");

    /// <summary>The name of the file beside it that is meant, whose last byte is <c>FF</c>.</summary>
    private string Named => Path.Combine(this.directory, "bad\uDCFF");

    [TestInitialize]
    public void CreateNeighbour()
    {
        this.directory = Directory.CreateTempSubdirectory("snip-miller-").FullName;
        File.WriteAllText(this.Neighbour, Original);
    }

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(this.directory, recursive: true);

    [TestMethod]
    public void Run_InPlaceOnNameFromFilesList_LeavesTheOtherFileAndFails()
    {
        string list = this.Write("list", this.Named + "\n");

        this.AssertRefused(this.Run("-I", "--files", list, "put", "$b=9"));
    }

    [TestMethod]
    public void Run_ReadingNameFromFilesList_ShowsNothingOfTheOtherFile()
    {
        string list = this.Write("list", this.Named + "\n");

        this.AssertRefused(this.Run("--files", list, "cat"));
    }

    [TestMethod]
    public void Run_InPlaceOnNameFromArgumentFile_LeavesTheOtherFileAndFails()
    {
        string arguments = this.Write("arguments", $"-I put '$b=9' '{this.Named}'\n");

        this.AssertRefused(this.Run("-s", arguments));
    }

    [TestMethod]
    public void Run_RedirectToNameFromRecord_LeavesTheOtherFileAndFails()
    {
        string input = this.Write("in", $"f={this.Named}\n");

        this.AssertRefused(this.Run("put", "-q", "tee > $f, $*", input));
    }

    [TestMethod]
    public void Run_NameWithRealReplacementCharacterInFilesList_IsRewritten()
    {
        string list = this.Write("list", this.Neighbour + "\n");

        Assert.AreEqual((0, string.Empty, string.Empty), this.Run("-I", "--files", list, "put", "$b=9"));
        Assert.AreEqual("a=2,b=9\n", File.ReadAllText(this.Neighbour));
    }

    [TestMethod]
    public void EveryOtherQuestion_OfTheDisk_IsRefusedToo()
    {
        MillerDiskFiles files = new(windows: false);

        Assert.IsNull(files.ReadStatus(this.Named));
        Assert.IsNull(files.NamesInFolder(this.Named));
        Assert.ThrowsExactly<IOException>(() => files.CreateDirectory(this.Named));
        Assert.ThrowsExactly<IOException>(() => files.ReadPrograms(this.Named));
        Assert.ThrowsExactly<IOException>(() => files.ThrowIfNotFound(this.Named));
        CollectionAssert.AreEqual(new[] { this.Neighbour }, Directory.GetFileSystemEntries(this.directory));
    }

    private void AssertRefused((int ExitCode, string Output, string Error) result)
    {
        Assert.AreEqual((1, string.Empty), (result.ExitCode, result.Output));
        StringAssert.Contains(result.Error, "the name is not UTF-8", StringComparison.Ordinal);
        Assert.AreEqual(Original, File.ReadAllText(this.Neighbour));
    }

    private string Write(string name, string text)
    {
        string path = Path.Combine(this.directory, name);
        File.WriteAllBytes(path, MillerTextEncoding.Instance.GetBytes(text));
        return path;
    }

    private (int ExitCode, string Output, string Error) Run(params string[] arguments)
    {
        FakeMillerSystem system = new();
        using StringWriter output = new();
        using StringWriter error = new();
        MillerCommand command = new(system.System with { Files = new MillerDiskFiles(windows: false) }, system.PortedVerbs);
        int exitCode = command.Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }
}
