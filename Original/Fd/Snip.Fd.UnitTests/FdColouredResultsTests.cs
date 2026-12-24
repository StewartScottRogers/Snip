using System.Runtime.InteropServices;
using Snip.Command.Abstractions;
using Snip.Fd.Exec;
using Snip.Fd.Output;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary><c>snip find --color always</c> on links, modes and special files. The expected bytes were measured on fd 10.5.2.</summary>
[TestClass]
public sealed class FdColouredResultsTests
{
    private const string LinkColours = "or=31:ln=36:mi=35:fi=32:di=34:ex=:su=:sg=";

    private static readonly char Separator = Path.DirectorySeparatorChar;

    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Directory.CreateTempSubdirectory("snip-fd-colour-").FullName;
        Directory.CreateDirectory(At("dir"));
        File.WriteAllText(At("dir", "file"), "x");
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    [TestMethod]
    [DataRow(null, "\e[38;5;203mdl\e[0m\n", "\e[38;5;203mfl\e[0m\n")]
    [DataRow(LinkColours, "\e[36mdl\e[0m\n", "\e[36mfl\e[0m\n")]
    [DataRow("ln=target:fi=32", "dl\n", "fl\n")]
    public void Run_LinkToADirectoryOrAFile_TakesTheLinkColour(string? lsColors, string toDirectory, string toFile)
    {
        LinkToTheDirectoryAndTheFile();

        Assert.AreEqual(toDirectory, Run(lsColors, "^dl$"));
        Assert.AreEqual(toFile, Run(lsColors, "^fl$"));
        Assert.AreEqual(toFile, Run(lsColors, "-t", "l", "^fl$"));
    }

    [TestMethod]
    [DataRow("nowhere", null, "\e[48;5;203;38;5;16mbroken\e[0m\n")]
    [DataRow("nowhere", LinkColours, "\e[31mbroken\e[0m\n")]
    [DataRow("nowhere", "mi=35", "\e[1;36mbroken\e[0m\n")]
    [DataRow("broken", null, "\e[48;5;203;38;5;16mbroken\e[0m\n")]
    [DataRow("other", LinkColours, "\e[31mbroken\e[0m\n")]
    public void Run_LinkToNothingOrInALoop_TakesTheOrphanColour(string target, string? lsColors, string expected)
    {
        File.CreateSymbolicLink(At("broken"), target);
        File.CreateSymbolicLink(At("other"), "broken");

        Assert.AreEqual(expected, Run(lsColors, "^broken$"));
    }

    [TestMethod]
    public void Run_FollowingLinks_TakesTheTargetsColourAndKeepsTheOrphans()
    {
        LinkToTheDirectoryAndTheFile();
        File.CreateSymbolicLink(At("broken"), "nowhere");

        Assert.AreEqual($"\e[34mdl\e[0m\e[34m{Separator}\e[0m\n", Run(LinkColours, "-L", "^dl$"));
        Assert.AreEqual("\e[32mfl\e[0m\n", Run(LinkColours, "-L", "^fl$"));
        Assert.AreEqual("\e[31mbroken\e[0m\n", Run(LinkColours, "-L", "^broken$"));
        Assert.AreEqual("\e[48;5;203;38;5;16mbroken\e[0m\n", Run(null, "-L", "^broken$"));
    }

    [TestMethod]
    public void Run_SearchPathThatIsALink_PaintsItAsAParentDirectory()
    {
        LinkToTheDirectoryAndTheFile();
        File.CreateSymbolicLink(At("dir", "bad"), "nowhere");

        Assert.AreEqual($"\e[34mdl{Separator}\e[0m\e[31mbad\e[0m\0", Run(LinkColours, "-0", "bad", "dl"));
    }

    [TestMethod]
    public void Run_NameWithAnEscapeCharacterAtATerminal_ShowsItAsText()
    {
        File.WriteAllText(At("zw\u200B.rs"), "x");

        Assert.AreEqual("\e[31mzw\\u{200B}.rs\e[0m\n", Run("*.rs=31", outputIsTerminal: true, new DiskWalkFileSystem(listsAsRust: true), null, "zw"));
        Assert.AreEqual("\e[31mzw\u200B.rs\e[0m\n", Run("*.rs=31", "zw"));
    }

    [TestMethod]
    public void Run_WithoutColour_ReadsNothingMoreAboutAnEntry()
    {
        LinkToTheDirectoryAndTheFile();
        CountingReader reader = new();
        FollowCountingFileSystem fileSystem = new();

        _ = Run(LinkColours, outputIsTerminal: false, fileSystem, reader, "--color", "never", ".");
        int withoutColour = reader.Reads;
        int followedWithoutColour = fileSystem.Follows;
        _ = Run(LinkColours + "mh=3", outputIsTerminal: false, fileSystem, reader, ".");

        Assert.AreEqual(0, withoutColour);
        Assert.AreEqual(2, reader.Reads, "one for the file and one for the directory");
        Assert.AreEqual(2, fileSystem.Follows - followedWithoutColour, "one for each link");
    }

    [TestMethod]
    [DataRow("a\uFFFD.rs", false, null)]
    [DataRow("a\uFFFD.rs", true, "a\uFFFD.rs")]
    [DataRow("a\U0001F600.rs", true, "a\U0001F600.rs")]
    [DataRow("a.rs", false, "a.rs")]
    public void Name_OfAFile_IsNullWhenItIsNotValidUnicode(string name, bool isReadable, string? expected)
    {
        FdWalkedEntryForColour entry = Coloured(name, isReadable ? new FdFileStatus(FdFileKind.File, 0x1ED) : null);

        Assert.AreEqual(expected, entry.Name);
    }

    [TestMethod]
    public void Name_HoldingHalfOfASurrogatePair_IsNull()
    {
        // Not data rows: an attribute cannot hold half of a pair.
        FdFileStatus status = new(FdFileKind.File, 0);

        Assert.IsNull(Coloured("a" + (char)0xD800 + ".rs", status).Name);
        Assert.IsNull(Coloured("a" + (char)0xDC00, status).Name);
    }

    [TestMethod]
    public void Status_ThatCannotBeRead_IsAFileWithNoModeBits()
    {
        FdWalkedEntryForColour unreadable = Coloured("a", null);
        FdWalkedEntryForColour pipe = Coloured("a", new FdFileStatus(FdFileKind.Pipe, 0x1ED));

        Assert.AreEqual((FdFileKind.File, 0), (unreadable.Kind, unreadable.Mode));
        Assert.AreEqual((FdFileKind.Pipe, 0x1ED), (pipe.Kind, pipe.Mode));
        Assert.AreEqual(3, pipe.HardLinkCount);
    }

    [TestMethod]
    public void WindowsFdFileStatusReader_AnyPath_IsAFileWithNoModeBitsAndOneHardLink()
    {
        WindowsFdFileStatusReader reader = new();

        Assert.AreEqual(new FdFileStatus(FdFileKind.File, 0), reader.Read(At("missing")));
        Assert.AreEqual(1, reader.ReadHardLinkCount(At("missing")));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void UnixFdFileStatusReader_FilesPipesAndDevices_ReadsKindModeAndHardLinks()
    {
        UnixFdFileStatusReader reader = new();
        Assert.AreEqual(0, MakeNamedPipe(At("pipe"), 0x180));
        Assert.AreEqual(0, MakeHardLink(At("dir", "file"), At("hard")));
        SetMode(At("dir", "file"), (UnixFileMode)0x9E8);

        Assert.AreEqual(new FdFileStatus(FdFileKind.File, 0x9E8), reader.Read(At("hard")));
        Assert.AreEqual(FdFileKind.Directory, reader.Read(At("dir"))?.Kind);
        Assert.AreEqual(new FdFileStatus(FdFileKind.Pipe, 0x180), reader.Read(At("pipe")));
        Assert.AreEqual(FdFileKind.CharacterDevice, reader.Read("/dev/null")?.Kind);
        Assert.IsNull(reader.Read(At("missing")));
        Assert.AreEqual(2, reader.ReadHardLinkCount(At("hard")));
        Assert.AreEqual(1, reader.ReadHardLinkCount(At("pipe")));
        Assert.AreEqual(1, reader.ReadHardLinkCount(At("missing")));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_OnUnix_PaintsModesAndPipesInTheirColours()
    {
        Assert.AreEqual(0, MakeNamedPipe(At("pipe.rs"), 0x180));
        File.WriteAllText(At("setuid"), "x");
        SetMode(At("setuid"), (UnixFileMode)0x9ED);
        Directory.CreateDirectory(At("open"));
        SetMode(At("open"), (UnixFileMode)0x1FF);

        Assert.AreEqual("\e[33mpipe.rs\e[0m\n", Run(string.Empty, "pipe"));
        Assert.AreEqual("\e[41;37msetuid\e[0m\n", Run(string.Empty, "setuid"));
        Assert.AreEqual("\e[42;34mopen\e[0m\e[1;34m/\e[0m\n", Run(string.Empty, "open"));
    }

    private static void SetMode(string path, UnixFileMode mode)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, mode);
        }
    }

    private static FdWalkedEntryForColour Coloured(string name, FdFileStatus? status) =>
        new(new WalkEntry(name, name, name, 1, FileAttributes.Normal, IsDirectory: false, IsLink: false), new CountingReader(status), new DiskWalkFileSystem(listsAsRust: true));

    private void LinkToTheDirectoryAndTheFile()
    {
        Directory.CreateSymbolicLink(At("dl"), "dir");
        File.CreateSymbolicLink(At("fl"), Path.Join("dir", "file"));
    }

    private string At(params string[] names) => Path.Join([root, .. names]);

    private string Run(string? lsColors, params string[] arguments) =>
        Run(lsColors, outputIsTerminal: false, new DiskWalkFileSystem(listsAsRust: true), null, arguments);

    private string Run(string? lsColors, bool outputIsTerminal, IWalkFileSystem fileSystem, IFdFileStatusReader? reader, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdSearch search = new(
            fileSystem,
            new DiskIgnoreFileSystem(),
            NoGlobalIgnoreFiles.Create(),
            FdEntryInspector.ForCurrentPlatform,
            TimeProvider.System,
            name => name == FdSearch.LsColorsVariable ? lsColors : null,
            () => outputIsTerminal,
            FdSearch.LaunchProcesses,
            reader);
        string[] all = arguments.Contains("--color") ? arguments : ["--color", "always", .. arguments];
        int exitCode = new FdCommand(search, () => root).Run(new SnipInvocation(all, TextReader.Null, output, error, CancellationToken.None));
        Assert.AreEqual(0, exitCode, error.ToString());
        Assert.AreEqual(string.Empty, error.ToString());
        return output.ToString();
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_MkFifo")]
    private static extern int MakeNamedPipe([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int mode);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Link")]
    private static extern int MakeHardLink([MarshalAs(UnmanagedType.LPUTF8Str)] string source, [MarshalAs(UnmanagedType.LPUTF8Str)] string link);

    /// <summary>Answers with one status and three hard links, and counts the statuses asked for.</summary>
    private sealed class CountingReader(FdFileStatus? status = null) : IFdFileStatusReader
    {
        public int Reads { get; private set; }

        public FdFileStatus? Read(string path)
        {
            Reads++;
            return status;
        }

        public long ReadHardLinkCount(string path) => 3;
    }

    /// <summary>The real disk, counting how often a link is followed.</summary>
    private sealed class FollowCountingFileSystem : IWalkFileSystem
    {
        private readonly DiskWalkFileSystem disk = new();

        public int Follows { get; private set; }

        public DirectoryItem Describe(string path) => disk.Describe(path);

        public IEnumerable<DirectoryItem> List(string path) => disk.List(path);

        public FollowedFile Follow(string path)
        {
            Follows++;
            return disk.Follow(path);
        }
    }
}
