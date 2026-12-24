using System.Runtime.InteropServices;
using Snip.Command.Abstractions;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary><c>snip find -S</c> end to end. What it keeps was measured on fd 10.5.2.</summary>
[TestClass]
public sealed class FdSizeFilterTests
{
    private const int OwnerMayReadAndWrite = 0x180;

    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Directory.CreateTempSubdirectory("snip-fd-size-").FullName;
        Directory.CreateDirectory(At("folder"));
        foreach (int length in new[] { 0, 999, 1000, 1024, 1025 })
        {
            File.WriteAllBytes(At($"f{length}"), new byte[length]);
        }
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    [TestMethod]
    [DataRow("f1000 f1024 f1025", "-S", "+1k")]
    [DataRow("f0 f1000 f999", "-S", "-1k")]
    [DataRow("f1024", "--size", "1ki")]
    [DataRow("f0", "-S", "0b")]
    [DataRow("f0 f1000 f1024 f1025 f999", "-S", "+0b")]
    [DataRow("f1000 f1024", "-S", "+1k", "-S", "-1ki")]
    [DataRow("", "-S", "1k", "-S", "1ki")]
    [DataRow("", "-S", "+0b", "-t", "d")]
    [DataRow("f1025", "-S", "+1k", "5$")]
    [DataRow("f1000 f1024 f1025", "-S", "+1k", "--changed-within", "1d")]
    [DataRow("", "-S", "+1k", "--changed-before", "1d")]
    public void Run_WithSize_KeepsFilesThatMeetEveryConstraint(string expected, params string[] arguments) =>
        Assert.AreEqual(expected, FoundNames(arguments));

    [TestMethod]
    public void Run_WithSizeOnLinks_JudgesALinkToAFileByItsOwnLengthUnlessFollowed()
    {
        File.CreateSymbolicLink(At("link"), "f1000");
        File.CreateSymbolicLink(At("nothing"), "nowhere");
        Directory.CreateSymbolicLink(At("to-folder"), "folder");
        string ownLength = OperatingSystem.IsWindows() ? "0b" : "5b";

        Assert.AreEqual("link", FoundNames("-t", "l", "-S", ownLength));
        Assert.AreEqual("link", FoundNames("-t", "l", "-S", "+0b"));
        Assert.AreEqual("f1000 link", FoundNames("-L", "-S", "1k"));
        Assert.AreEqual(string.Empty, FoundNames("-L", "-t", "l", "-S", "+0b"));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Read_PipeOrDevice_IsNull()
    {
        Assert.AreEqual(0, MakeNamedPipe(At("pipe"), OwnerMayReadAndWrite));

        Assert.IsNull(FdFileLength.Read(At("pipe")));
        Assert.IsNull(FdFileLength.Read("/dev/null"));
    }

    [TestMethod]
    public void Read_FileOrNothing_IsItsLengthOrNull()
    {
        Assert.AreEqual(999L, FdFileLength.Read(At("f999")));
        Assert.IsNull(FdFileLength.Read(At("missing")));
        Assert.IsNull(FdFileLength.Read(At("f999.")), "f999 is a file, but f999. is not");
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(@"C:\t\a", @"C:\t\a")]
    [DataRow(@"C:\t\a.", @"\\?\C:\t\a.")]
    [DataRow(@"C:\t.\a ", @"\\?\C:\t\a ")]
    [DataRow(@"\\server\share\a.", @"\\?\UNC\server\share\a.")]
    [DataRow(@"\\?\C:\t\a.", @"\\?\C:\t\a.")]
    public void ExactPath_OnWindows_KeepsTheDotOrSpaceAtTheEndOfTheName(string path, string expected) =>
        Assert.AreEqual(expected, FdFileLength.ExactPath(path, isWindows: true));

    [TestMethod]
    public void ExactPath_Elsewhere_IsThePath() => Assert.AreEqual("/t/a.", FdFileLength.ExactPath("/t/a.", isWindows: false));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_NamesEndingInADotOrSpaceOnWindows_AreJudgedByTheirOwnLengthWhenTheNameWithoutThemIsAFile()
    {
        string exact = @"\\?\" + root + @"\folder\";
        File.WriteAllBytes(exact + "a", new byte[10]);
        File.WriteAllBytes(exact + "a.", new byte[20]);
        File.WriteAllBytes(exact + "b ", new byte[30]);
        try
        {
            Assert.AreEqual(@"folder\a", FoundNames("-S", "10b"));
            Assert.AreEqual(@"folder\a.", FoundNames("-S", "20b"));
            Assert.AreEqual(string.Empty, FoundNames("-S", "30b"));
        }
        finally
        {
            File.Delete(exact + "a.");
            File.Delete(exact + "b ");
        }
    }

    private string At(string name) => Path.Join(root, name);

    private string FoundNames(params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdSearch search = new(new DiskWalkFileSystem(), new DiskIgnoreFileSystem(), NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, TimeProvider.System);

        int exitCode = new FdCommand(search, () => root).Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error.ToString());
        return output.ToString().TrimEnd('\n').Replace('\n', ' ');
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_MkFifo")]
    private static extern int MakeNamedPipe([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int mode);
}
