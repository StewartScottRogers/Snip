using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Snip.Command.Abstractions;
using Snip.Fd.Filters;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary><c>snip find -t</c> end to end. What it keeps was measured on fd 10.5.2 for Linux, as an ordinary user and as root, and for Windows.</summary>
[TestClass]
public sealed class FdTypeFilterTests
{
    private const UnixFileMode ReadWrite = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const UnixFileMode ReadWriteExecute = ReadWrite | UnixFileMode.UserExecute;

    // Far more than a search of a few files takes, and only reached by one that waits for a pipe's writer.
    private static readonly TimeSpan LongestWait = TimeSpan.FromMinutes(1);

    // .NET deletes a socket's file with the socket, so each stays open until the test ends.
    private readonly List<Socket> sockets = [];

    private string root = string.Empty;

    public TestContext TestContext { get; set; } = null!;

    [TestInitialize]
    public void CreateRoot() => root = Directory.CreateTempSubdirectory("snip-fd-type-").FullName;

    [TestCleanup]
    public void DeleteRoot()
    {
        sockets.ForEach(socket => socket.Dispose());
        Directory.Delete(root, recursive: true);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("-t p", "pipe pipex")]
    [DataRow("-t s", "sock sockx")]
    [DataRow("-t b", "")]
    [DataRow("-t c", "")]
    [DataRow("-t f", "blank plain run")]
    [DataRow("-t e", "blank folder/")]
    [DataRow("-t x", "run")]
    [DataRow("-t f -t p", "blank pipe pipex plain run")]
    [DataRow("-t e -t p", "blank folder/")]
    [DataRow("-t x -t p", "pipex run")]
    [DataRow("-t x -t s", "run sockx")]
    [DataRow("-t x -t d", "folder/ run")]
    [DataRow("-t x -t l", "l-folder l-pipex l-run run")]
    [DataRow("-t x -t e", "")]
    [DataRow("-t l", "l-chr l-folder l-nothing l-pipe l-pipex l-plain l-run l-sock")]
    [DataRow("-L -t p", "l-pipe l-pipex pipe pipex")]
    [DataRow("-L -t s", "l-sock sock sockx")]
    [DataRow("-L -t c", "l-chr")]
    [DataRow("-L -t f", "blank l-plain l-run plain run")]
    [DataRow("-L -t x", "l-run run")]
    [DataRow("-L -t e", "blank folder/ l-folder/")]
    [DataRow("-L -t l", "l-nothing")]
    [DataRow("-L -t x -t l", "l-run run")]
    [DataRow("-H -t p", ".hidden-pipe pipe pipex")]
    [DataRow("-t p -S +0b", "")]
    [DataRow("-t f -S +1b", "plain run")]
    [DataRow("-t p --changed-within 1d x$", "pipex")]
    public async Task Run_WithTypes_TellsPipesSocketsAndDevicesFromFilesWithoutOpeningThem(string arguments, string expected)
    {
        WriteUnixTree();

        Assert.AreEqual(expected, await FoundNamesAsync(arguments.Split(' ')));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task Run_WithExecutableOnUnix_AsksWhetherTheUserRunningItMayExecuteAFile()
    {
        WriteUnixFile("of-group", ReadWrite | UnixFileMode.GroupExecute);
        WriteUnixFile("of-others", ReadWrite | UnixFileMode.OtherExecute);
        WriteUnixFile("only-execute", UnixFileMode.UserExecute);

        Assert.AreEqual(Environment.IsPrivilegedProcess ? "of-group of-others only-execute" : "only-execute", await FoundNamesAsync("-t", "x"));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task Run_InAFolderThatMayOnlyBeListed_TellsPipesAndLinksFromFilesAndPassesOverTimes()
    {
        string folder = Directory.CreateDirectory(At("only-list")).FullName;
        File.WriteAllText(Path.Join(folder, "file"), "x");
        File.CreateSymbolicLink(Path.Join(folder, "link"), "file");
        Assert.AreEqual(0, MakeNamedPipe(Path.Join(folder, "pipe"), (int)ReadWrite));
        ChangeUnixMode(folder, ReadWrite);
        try
        {
            Assert.AreEqual("only-list/file", await FoundNamesAsync("-t", "f"));
            Assert.AreEqual("only-list/pipe", await FoundNamesAsync("-t", "p"));
            Assert.AreEqual("only-list/link", await FoundNamesAsync("-t", "l"));
            Assert.AreEqual(Environment.IsPrivilegedProcess ? "only-list/file" : string.Empty, await FoundNamesAsync("-t", "f", "--changed-within", "1d"));
        }
        finally
        {
            ChangeUnixMode(folder, ReadWriteExecute);
        }
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task Run_WithEmpty_LeavesOutAFolderThatMayNotBeListed()
    {
        string folder = Directory.CreateDirectory(At("closed")).FullName;
        Directory.CreateDirectory(At("open"));
        ChangeUnixMode(folder, UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        try
        {
            Assert.AreEqual(Environment.IsPrivilegedProcess ? "closed/ open/" : "open/", await FoundNamesAsync("-t", "e"));
        }
        finally
        {
            ChangeUnixMode(folder, ReadWriteExecute);
        }
    }

    [TestMethod]
    [DataRow("-t f", "gone.exe kept")]
    [DataRow("-t e", "")]
    [DataRow("-t f -S +0b", "kept")]
    [DataRow("-t f --changed-before 1d", "")]
    public async Task Run_WithAFileDeletedDuringTheWalk_JudgesItByWhatTheFolderListed(string arguments, string expected)
    {
        File.WriteAllText(At("gone.exe"), string.Empty);
        File.WriteAllText(At("kept"), "x");

        Assert.AreEqual(expected, await FoundNamesAsync(arguments.Split(' '), new DeletingFileSystem()));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task Run_WithExecutableAndAFileDeletedDuringTheWalkOnWindows_LeavesItOut()
    {
        File.WriteAllText(At("gone.exe"), "x");
        File.WriteAllText(At("kept"), "x");

        Assert.AreEqual("kept", await FoundNamesAsync(["-t", "x"], new DeletingFileSystem()));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("-t x", "a.b.exe b.bat c.com k.cmd noext run.exe")]
    [DataRow("-t x -e exe", "a.b.exe run.exe")]
    [DataRow("-H -t x", ".profile a.b.exe b.bat c.com k.cmd noext run.exe")]
    [DataRow("-t x -t d", @"a.b.exe b.bat c.com folder.exe\ folder.txt\ k.cmd noext run.exe")]
    [DataRow("-t x -t l", "a.b.exe b.bat c.com k.cmd l-folder.txt l-noext l-text.exe noext run.exe")]
    [DataRow("-L -t x", "a.b.exe b.bat c.com k.cmd l-noext l-text.exe noext run.exe")]
    [DataRow("-t x -t e", "noext")]
    [DataRow("-t p -t s -t b -t c", "")]
    public async Task Run_WithExecutableOnWindows_KeepsWhatEndsInALowerCaseProgramExtensionOrHasNone(string arguments, string expected)
    {
        foreach (string name in new[] { "run.exe", "a.b.exe", "b.bat", "c.com", "k.cmd", "UPPER.EXE", "a.exe.txt", "s.ps1", "v.vbs", ".profile" })
        {
            File.WriteAllText(At(name), "x");
        }

        File.WriteAllText(At("noext"), string.Empty);
        Directory.CreateDirectory(At("folder.exe"));
        Directory.CreateDirectory(At("folder.txt"));
        File.CreateSymbolicLink(At("l-text.exe"), "s.ps1");
        File.CreateSymbolicLink(At("l-run.txt"), "run.exe");
        File.CreateSymbolicLink(At("l-noext"), "s.ps1");
        File.CreateSymbolicLink(At("l-nothing.exe"), "nowhere");
        Directory.CreateSymbolicLink(At("l-folder.txt"), "folder.txt");

        Assert.AreEqual(expected, await FoundNamesAsync(arguments.Split(' ')));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [SupportedOSPlatform("windows")]
    public async Task Run_WithExecutableOnWindows_LeavesOutWhatTheUserMayNotExecuteAndWhatAnotherProgramKeepsToItself()
    {
        File.WriteAllText(At("denied.exe"), "x");
        Directory.CreateDirectory(At("denied"));
        DenyExecute(new FileInfo(At("denied.exe")));
        DenyExecute(new DirectoryInfo(At("denied")));
        using FileStream inUse = new(At("in-use.exe"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using FileStream shared = new(At("shared.exe"), FileMode.CreateNew, FileAccess.Write, FileShare.Read);

        Assert.AreEqual("shared.exe", await FoundNamesAsync("-t", "x", "-t", "d"));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task Run_WithExecutableOnWindows_LooksAtTheFileItsPlainPathNamesAndNeverAtADevice()
    {
        string[] names = ["a", "a ", "b ", "run.exe", "run.exe.", "NUL"];
        foreach (string name in names)
        {
            File.WriteAllText(@"\\?\" + At(name), "x");
        }

        try
        {
            // fd lists "a " because a is executable.
            Assert.AreEqual("a a  run.exe", await FoundNamesAsync("-t", "x"));
        }
        finally
        {
            foreach (string name in names)
            {
                File.Delete(@"\\?\" + At(name));
            }
        }
    }

    [TestMethod]
    [DataRow(".", 0, 0)]
    [DataRow(". -t d", 0, 0)]
    [DataRow(". -t l -t d", 0, 0)]
    [DataRow(". -t e -t d", 0, 0)]
    [DataRow(". -t f", 3, 0)]
    [DataRow(". -t x", 3, 3)]
    [DataRow("two -t x", 1, 1)]
    [DataRow(". -e txt -t x", 1, 1)]
    [DataRow("missing -t x -t f", 0, 0)]
    public async Task Run_ReadsNoTypeThatNoOptionAsksAbout(string arguments, int kindsRead, int executablesRead)
    {
        File.WriteAllText(At("one"), "x");
        File.WriteAllText(At("two"), "x");
        File.WriteAllText(At("three.txt"), "x");
        Directory.CreateDirectory(At("folder"));
        CountingTypeReader reader = new();

        await FoundNamesAsync(arguments.Split(' '), new DiskWalkFileSystem(listsAsRust: true), new FdEntryInspector(reader));

        Assert.HasCount(kindsRead, reader.KindsRead);
        Assert.HasCount(executablesRead, reader.ExecutablesRead);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ReadLastWriteTime_OfAPathWindowsRefuses_IsNull() =>
        Assert.IsNull(FdEntryInspector.ReadLastWriteTime(At("a|b")));

    [TestMethod]
    [DataRow(EntryKind.BlockDevice, EntryTypes.BlockDevice, true)]
    [DataRow(EntryKind.BlockDevice, EntryTypes.File, false)]
    [DataRow(EntryKind.BlockDevice, EntryTypes.Empty, false)]
    [DataRow(EntryKind.CharDevice, EntryTypes.CharDevice, true)]
    [DataRow(EntryKind.Other, EntryTypes.File, false)]
    public void Describe_GivesTheKindRead(EntryKind kind, EntryTypes types, bool isKept)
    {
        TypeFilter filter = new(types);
        WalkEntry entry = new("x", At("x"), "x", 1, FileAttributes.Normal, IsDirectory: false, IsLink: false);

        FilterEntry described = new FdEntryInspector(new CountingTypeReader { Kind = kind }).Describe(entry, entry.FullPath, filter);

        Assert.AreEqual(kind, described.Kind);
        Assert.AreEqual(isKept, filter.IsMatch(described));
    }

    private void WriteUnixTree()
    {
        WriteUnixFile("plain", ReadWrite);
        WriteUnixFile("run", ReadWriteExecute);
        File.WriteAllText(At("blank"), string.Empty);
        Directory.CreateDirectory(At("folder"));
        Assert.AreEqual(0, MakeNamedPipe(At("pipe"), (int)ReadWrite));
        Assert.AreEqual(0, MakeNamedPipe(At(".hidden-pipe"), (int)ReadWrite));
        Assert.AreEqual(0, MakeNamedPipe(At("pipex"), (int)ReadWriteExecute));
        MakeSocket(At("sock"), ReadWrite);
        MakeSocket(At("sockx"), ReadWriteExecute);
        foreach (string target in new[] { "plain", "run", "pipe", "pipex", "sock", "folder", "nothing" })
        {
            File.CreateSymbolicLink(At("l-" + target), target);
        }

        File.CreateSymbolicLink(At("l-chr"), "/dev/null");
    }

    private void MakeSocket(string path, UnixFileMode mode)
    {
        Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        sockets.Add(socket);
        socket.Bind(new UnixDomainSocketEndPoint(path));
        ChangeUnixMode(path, mode);
    }

    private void WriteUnixFile(string name, UnixFileMode mode)
    {
        File.WriteAllText(At(name), "x");
        ChangeUnixMode(At(name), mode);
    }

    private static void ChangeUnixMode(string path, UnixFileMode mode)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, mode);
        }
    }

    [SupportedOSPlatform("windows")]
    private static void DenyExecute(FileSystemInfo entry)
    {
        System.Security.AccessControl.FileSystemAccessRule everyone = new(
            new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.WorldSid, null),
            System.Security.AccessControl.FileSystemRights.ExecuteFile,
            System.Security.AccessControl.AccessControlType.Deny);
        if (entry is FileInfo file)
        {
            System.Security.AccessControl.FileSecurity security = file.GetAccessControl();
            security.AddAccessRule(everyone);
            file.SetAccessControl(security);
        }
        else if (entry is DirectoryInfo directory)
        {
            System.Security.AccessControl.DirectorySecurity security = directory.GetAccessControl();
            security.AddAccessRule(everyone);
            directory.SetAccessControl(security);
        }
    }

    private string At(string name) => Path.Join(root, name);

    private Task<string> FoundNamesAsync(params string[] arguments) => FoundNamesAsync(arguments, new DiskWalkFileSystem(listsAsRust: true));

    private async Task<string> FoundNamesAsync(string[] arguments, IWalkFileSystem fileSystem, FdEntryInspector? inspector = null)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdSearch search = new(
            fileSystem, new DiskIgnoreFileSystem(), NoGlobalIgnoreFiles.Create(), inspector ?? FdEntryInspector.ForCurrentPlatform, TimeProvider.System, _ => null, () => false, FdSearch.LaunchProcesses);
        SnipInvocation invocation = new(arguments, TextReader.Null, output, error, TestContext.CancellationToken);

        int exitCode = await Task.Run(() => new FdCommand(search, () => root).Run(invocation), TestContext.CancellationToken).WaitAsync(LongestWait, TestContext.CancellationToken);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error.ToString());
        return string.Join(' ', output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Order(StringComparer.Ordinal));
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_MkFifo")]
    private static extern int MakeNamedPipe([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int mode);

    /// <summary>The real disk, on which each entry named <c>gone</c> is deleted as soon as its folder is listed.</summary>
    private sealed class DeletingFileSystem : IWalkFileSystem
    {
        private readonly DiskWalkFileSystem disk = new(listsAsRust: true);

        public DirectoryItem Describe(string path) => disk.Describe(path);

        public FollowedFile Follow(string path) => disk.Follow(path);

        public IEnumerable<DirectoryItem> List(string path)
        {
            DirectoryItem[] items = [.. disk.List(path)];
            File.Delete(Path.Join(path, "gone.exe"));
            return items;
        }
    }

    /// <summary>Gives one kind for every entry, counts none executable, and remembers what it was asked.</summary>
    private sealed class CountingTypeReader : IFdEntryTypeReader
    {
        public EntryKind Kind { get; init; } = EntryKind.File;

        public ConcurrentBag<string> KindsRead { get; } = [];

        public ConcurrentBag<string> ExecutablesRead { get; } = [];

        public IFdEntryTypeReader ForOneSearch() => this;

        public EntryKind ReadKind(string path)
        {
            KindsRead.Add(path);
            return Kind;
        }

        public bool IsExecutable(string path, bool mayLeadToDirectory)
        {
            ExecutablesRead.Add(path);
            return false;
        }
    }
}
