using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 with <c>-t</c>/<c>--type</c> on one tree and compares exit code, standard error and the
/// lines of standard output. On Linux and macOS the tree holds pipes, sockets, a character device's link and, when root runs the tests, devices.
/// </summary>
/// <remarks>The lines are sorted first, because fd's walk order is not stable. What differs in a folder that may only be listed is in KnownDifferences.txt and kept out of the tree.</remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class FdTypeDifferentialTests
{
    private const UnixFileMode ReadWrite = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const UnixFileMode ReadWriteExecute = ReadWrite | UnixFileMode.UserExecute;

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    private static readonly string[] Types = ["f", "d", "l", "x", "e", "p", "s", "b", "c"];

    private readonly List<Socket> sockets = [];

    public TestContext TestContext { get; set; } = null!;

    [TestCleanup]
    public void CloseSockets() => sockets.ForEach(socket => socket.Dispose());

    [TestMethod]
    [DataRow("")]
    [DataRow("-L")]
    [DataRow("-H")]
    public async Task EachTypeAndEachPairOfTypes_MatchFd(string option)
    {
        string[] options = option.Length == 0 ? [] : [option];
        await AssertMatchFdAsync(
            [
                .. from first in Types
                   from second in Types
                   where string.CompareOrdinal(first, second) <= 0
                   select (string[])[.. options, "-t", first, "-t", second],
            ]);
    }

    [TestMethod]
    public async Task TypesWithOtherFilters_MatchFd()
    {
        string[] commandLines =
        [
            "-t x -t d -t l -t p -t s -t b -t c -t e", "-L -t x -t d -t l -t p -t s -t b -t c", "-t x -S +1b", "-t p -S +0b", "-t f -S +1b", "-L -t f -S +0b",
            "-t x -e exe", "-t f -e exe", "-t p -e exe", "-t x -d 1", "-t f . folder", "-t x -p run", "-t p --changed-within 1d x", "--changed-within 1d", "--changed-before 1d", "-t l --changed-within 1d", "-t x --changed-before 1d",
            "-t e --show-errors", "-t x --show-errors", "-L -t e --show-errors", "-t x --color always", "-t p -d 1 --color always", "-t s -t l -d 1 --color always",
            "-t p -x git --version", "-t x -a", "-t f -0", "-t x noext", "-t x -t p nothing-like-this", "-L -t x -t p l-", "-t x . run", "-t p . pipe",
        ];
        string[] ownerCommandLines =
        [
            "-t x --owner root", "-t x --owner !root", "-t p --owner !root", "-t b --owner root", "-L -t c --owner root", "-L -t c --owner !root",
        ];

        await AssertMatchFdAsync([.. commandLines.Concat(OperatingSystem.IsWindows() ? [] : ownerCommandLines).Select(line => line.Split(' '))]);
    }

    private void WriteTree(string root)
    {
        foreach (string name in new[] { "run.exe", "UPPER.EXE", "a.b.exe", "b.bat", "a.exe.txt", "noext", ".hidden", ".hidden.exe", "s.ps1" })
        {
            File.WriteAllText(Path.Combine(root, name), "x");
        }

        File.WriteAllText(Path.Combine(root, "blank"), string.Empty);
        File.WriteAllText(Path.Combine(root, "blank.exe"), string.Empty);
        Directory.CreateDirectory(Path.Combine(root, "folder"));
        File.WriteAllText(Path.Combine(root, "folder", "run.exe"), "x");
        Directory.CreateDirectory(Path.Combine(root, "folder.exe"));
        if (!OperatingSystem.IsWindows())
        {
            WriteUnixEntries(root);
        }

        foreach (string target in new[] { "run.exe", "noext", "blank", "nothing", "pipe", "pipex", "sock", "block", "character", "of-group" })
        {
            File.CreateSymbolicLink(Path.Combine(root, "l-" + target), target);
        }

        File.CreateSymbolicLink(Path.Combine(root, "l-text.exe"), "s.ps1");
        File.CreateSymbolicLink(Path.Combine(root, "l-null"), OperatingSystem.IsWindows() ? "missing" : "/dev/null");
        Directory.CreateSymbolicLink(Path.Combine(root, "l-folder"), "folder");
        Directory.CreateSymbolicLink(Path.Combine(root, "l-folder.txt"), "folder.exe");
    }

    private void WriteUnixEntries(string root)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        File.SetUnixFileMode(Path.Combine(root, "run.exe"), ReadWriteExecute);
        File.SetUnixFileMode(Path.Combine(root, "blank"), ReadWriteExecute);
        File.SetUnixFileMode(Path.Combine(root, ".hidden"), ReadWriteExecute);
        foreach ((string name, UnixFileMode mode) in new[] { ("of-group", ReadWrite | UnixFileMode.GroupExecute), ("of-others", ReadWrite | UnixFileMode.OtherExecute), ("only-execute", UnixFileMode.UserExecute) })
        {
            File.WriteAllText(Path.Combine(root, name), "x");
            File.SetUnixFileMode(Path.Combine(root, name), mode);
        }

        MakeSocket(Path.Combine(root, "sock"), ReadWrite);
        MakeSocket(Path.Combine(root, "sockx"), ReadWriteExecute);
        string onlyList = Directory.CreateDirectory(Path.Combine(root, "only-list")).FullName;
        File.WriteAllText(Path.Combine(onlyList, "file"), "x");
        Directory.CreateDirectory(Path.Combine(onlyList, "folder"));
        foreach (string pipe in new[] { Path.Combine(root, "pipe"), Path.Combine(root, ".pipe"), Path.Combine(root, "pipe.exe"), Path.Combine(onlyList, "pipe") })
        {
            Assert.AreEqual(0, MakeNamedPipe(pipe, (int)ReadWrite));
        }

        Assert.AreEqual(0, MakeNamedPipe(Path.Combine(root, "pipex"), (int)ReadWriteExecute));
        if (Environment.IsPrivilegedProcess)
        {
            MakeDevice(root, "block", "b", "7", "99");
            MakeDevice(root, "character", "c", "1", "3");
        }

        Directory.CreateDirectory(Path.Combine(root, "closed"));
        File.SetUnixFileMode(Path.Combine(root, "closed"), UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        File.SetUnixFileMode(onlyList, ReadWrite);
    }

    // Some containers and file systems refuse devices to root too; the tree then has none, for fd as for snip.
    private static void MakeDevice(string root, string name, string type, string major, string minor)
    {
        using Process mknod = Process.Start("mknod", [Path.Combine(root, name), type, major, minor]);
        mknod.WaitForExit();
    }

    private void MakeSocket(string path, UnixFileMode mode)
    {
        if (!OperatingSystem.IsWindows())
        {
            Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            sockets.Add(socket);
            socket.Bind(new UnixDomainSocketEndPoint(path));
            File.SetUnixFileMode(path, mode);
        }
    }

    private static void OpenFoldersToTheirOwner(string root)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(Path.Combine(root, "closed"), ReadWriteExecute);
            File.SetUnixFileMode(Path.Combine(root, "only-list"), ReadWriteExecute);
        }
    }

    private static string[] SortedLines(ReadOnlyMemory<byte> text) => [.. Encoding.UTF8.GetString(text.Span).Split('\n').Order(StringComparer.Ordinal)];

    private async Task AssertMatchFdAsync(string[][] commandLines)
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-fd-type-");
        string root = temporary.CreateSubdirectory("tree").FullName;
        try
        {
            WriteTree(root);
            foreach (string[] arguments in commandLines)
            {
                ProcessResult upstream = await RunAsync(fd, arguments, temporary.FullName, root);
                ProcessResult snip = await RunAsync(SnipExecutablePath, ["find", .. arguments], temporary.FullName, root);

                string shown = "fd " + string.Join(' ', arguments);
                Assert.AreEqual(upstream.ExitCode, snip.ExitCode, shown);
                CollectionAssert.AreEqual(SortedLines(upstream.StandardError), SortedLines(snip.StandardError), shown);
                CollectionAssert.AreEqual(SortedLines(upstream.StandardOutput), SortedLines(snip.StandardOutput), $"{shown}\n{ProcessResultComparer.DescribeDifferences(upstream, snip)}");
            }
        }
        finally
        {
            OpenFoldersToTheirOwner(root);
            temporary.Delete(recursive: true);
        }
    }

    // Neither program may read the configuration of the user who runs the tests.
    private Task<ProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, string home, string directory) =>
        new ChildProcessRunner().RunAsync(
            new ProcessCommand(executablePath, arguments, directory)
            {
                Environment = new Dictionary<string, string?>
                {
                    ["MSYSTEM"] = null,
                    ["HOME"] = home,
                    ["USERPROFILE"] = home,
                    ["APPDATA"] = home,
                    ["XDG_CONFIG_HOME"] = null,
                },
            },
            TestContext.CancellationToken);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_MkFifo")]
    private static extern int MakeNamedPipe([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int mode);
}
