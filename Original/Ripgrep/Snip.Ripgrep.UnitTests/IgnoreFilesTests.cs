using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using Snip.Ignore;
using Snip.Ripgrep.Options.Flags;
using Snip.Ripgrep.Selecting;

namespace Snip.Ripgrep;

/// <summary>Pins which files ignore files leave out and how rg 16.0.0 words what is wrong with them.</summary>
[TestClass]
public sealed class IgnoreFilesTests : IDisposable
{
    private const int OwnerMayReadAndWrite = 0x180;
    private const string UnclosedX = "error parsing glob '{x': unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)";

    private readonly RipgrepFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("", "")]
    [DataRow("--no-ignore", "dot|excluded|global|pdot|pvcs|rg|vcs")]
    [DataRow("--no-ignore-dot", "dot|pdot|rg")]
    [DataRow("--no-ignore-exclude", "excluded")]
    [DataRow("--no-ignore-files", "named")]
    [DataRow("--no-ignore-global", "global")]
    [DataRow("--no-ignore-parent", "excluded|pdot|pvcs")]
    [DataRow("--no-ignore-vcs", "excluded|global|pvcs|vcs")]
    [DataRow("--ignore-vcs --no-ignore", "dot|excluded|global|pdot|pvcs|rg|vcs")]
    [DataRow("--no-ignore-files --no-ignore --ignore", "named")]
    [DataRow("--no-ignore --ignore-parent --ignore-vcs --ignore-exclude", "dot|global|pdot|rg")]
    public void Run_IgnoreFiles_EachHasItsOption(string options, string extra) => AssertLists(options, extra);

    [TestMethod]
    [DataRow("--ignore", "")]
    [DataRow("--ignore-dot", "excluded|global|pdot|pvcs|vcs")]
    [DataRow("--ignore-exclude", "dot|excluded|global|pdot|pvcs|rg|vcs")]
    [DataRow("--ignore-files", "dot|excluded|global|pdot|pvcs|rg|vcs")]
    [DataRow("--ignore-global", "dot|excluded|global|pdot|pvcs|rg|vcs")]
    [DataRow("--ignore-parent", "dot|excluded|global|pdot|pvcs|rg|vcs")]
    [DataRow("--ignore-vcs", "dot|excluded|global|pdot|pvcs|rg")]
    public void Run_IgnoreFlagAfterNoIgnore_UndoesItsPartOnly(string option, string extra)
    {
        AssertLists("--no-ignore " + option, extra);
        AssertLists("-u " + option, extra);
    }

    // The files p... are named in the ignore files of the directory above; the others each in one of their own.
    private void AssertLists(string options, string extra)
    {
        fixture.Variables[OperatingSystem.IsWindows() ? "USERPROFILE" : "HOME"] = Path.Join(fixture.Root, "home");
        fixture.Variables["GIT_CONFIG_GLOBAL"] = Path.Join(fixture.Root, "home", "config");
        fixture.Write("home/config", "[core]\n\texcludesFile = ~/excludes\n");
        fixture.Write("home/excludes", "global\n");
        fixture.Write(".git/info/exclude", "excluded\n");
        fixture.Write(".ignore", "pdot\n");
        fixture.Write(".gitignore", "pvcs\n");
        fixture.Write("tree/.ignore", "dot\n");
        fixture.Write("tree/.rgignore", "rg\n");
        fixture.Write("tree/.gitignore", "vcs\n");
        fixture.Write("extra", "named\n");
        foreach (string name in new[] { "dot", "excluded", "global", "kept", "named", "pdot", "pvcs", "rg", "vcs" })
        {
            fixture.Write("tree/" + name, "x\n");
        }

        RunResult result = fixture.Run($"--files --ignore-file extra {options} tree --sort path".Split(' ', StringSplitOptions.RemoveEmptyEntries));

        IEnumerable<string> expected = extra.Split('|', StringSplitOptions.RemoveEmptyEntries).Append("kept").Order(StringComparer.Ordinal);
        Assert.AreEqual(string.Concat(expected.Select(name => RipgrepFixture.Native($"tree/{name}\n"))), result.Output, options);
    }

    [TestMethod]
    public void Run_ParentRules_ApplyUnlessTurnedOff()
    {
        fixture.Write("ignored/sub/a.txt", "hello\n");
        fixture.Write("docs/.ignore", "*.txt\n");
        fixture.Write("docs/sub/a.txt", "hello\n");

        Assert.AreEqual(string.Empty, fixture.Run("--files docs/sub").Output);
        Assert.AreEqual(RipgrepFixture.Native("docs/sub/a.txt\n").Replace("docs" + Path.DirectorySeparatorChar, "docs/", StringComparison.Ordinal), fixture.Run("--files --no-ignore-parent docs/sub").Output);
    }

    [TestMethod]
    public void Run_HiddenFileAnIgnoreFileKeeps_IsSearched()
    {
        fixture.Write(".ignore", "!.hid.rs\n");

        Assert.AreEqual(".hid.rs:hello rs\n", fixture.Run("rs$").Output);
    }

    [TestMethod]
    public void From_HomeDirectory_IsThePlatformsVariable()
    {
        string windows = fixture.Write("windows/.gitconfig", "[core]\n\texcludesFile = ~/x\n");
        string unix = fixture.Write("unix/.gitconfig", "[core]\n\texcludesFile = ~/x\n");
        fixture.Variables["USERPROFILE"] = Path.GetDirectoryName(windows)!;
        fixture.Variables["HOME"] = Path.GetDirectoryName(unix)!;
        RipgrepSettings settings = RipgrepCommandLineParser.Parse(["x"], null, new DiskConfigFileReader(fixture.Root, isWindows: true)).Settings!;

        StringAssert.Contains(IgnoreSettings.From(settings, fixture.Environment with { IsWindows = true }).GlobalGitIgnoreFile, "windows");
        StringAssert.Contains(IgnoreSettings.From(settings, fixture.Environment with { IsWindows = false }).GlobalGitIgnoreFile, "unix");
    }

    [TestMethod]
    [DataRow(true, "USERPROFILE", null, "account")]
    [DataRow(true, "USERPROFILE", "", "account")]
    [DataRow(true, "USERPROFILE", "named", "named")]
    [DataRow(true, "HOME", "named", "account")]
    [DataRow(false, "HOME", null, "account")]
    [DataRow(false, "HOME", "", "account")]
    [DataRow(false, "HOME", "named", "named")]
    [DataRow(false, "USERPROFILE", "named", "account")]
    public void From_HomeDirectoryNotSetOrEmpty_IsTheAccounts(bool isWindows, string variable, string? value, string expected)
    {
        if (value is not null)
        {
            fixture.Variables[variable] = value;
        }

        RipgrepSettings settings = RipgrepCommandLineParser.Parse(["x"], null, new DiskConfigFileReader(fixture.Root, isWindows)).Settings!;
        fixture.Variables["GIT_CONFIG_SYSTEM"] = Path.Join(fixture.Root, "no-system-configuration");
        RipgrepEnvironment environment = fixture.Environment with { IsWindows = isWindows };

        string? file = IgnoreSettings.From(settings, environment with { FindAccountHome = () => "account" }).GlobalGitIgnoreFile;

        Assert.AreEqual(Path.GetFullPath(Path.Join(fixture.Root, expected, ".config/git/ignore")), Path.GetFullPath(file!));
        Assert.AreEqual(expected == "named", IgnoreSettings.From(settings, environment).GlobalGitIgnoreFile is not null, "an account without a home");
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("pipe")]
    [DataRow("/dev/zero")]
    [DataRow("/dev/null")]
    [DataRow("folder")]
    public void Run_UnixGlobalExcludesThatIsNoRegularFile_IsPassedOver(string target)
    {
        Directory.CreateDirectory(Path.Join(fixture.Root, "folder"));
        Assert.AreEqual(0, MakeNamedPipe(Path.Join(fixture.Root, "pipe"), OwnerMayReadAndWrite));
        File.CreateSymbolicLink(Path.Join(fixture.Root, "ex"), target);

        AssertGlobalExcludesArePassedOver("ex");
        AssertGlobalExcludesArePassedOver(target);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_WindowsGlobalExcludesThatIsNoRegularFile_IsPassedOver()
    {
        string name = "snip-rg-" + Guid.NewGuid().ToString("N");
        NamedPipeServerStream[] pipes = [.. Enumerable.Range(0, 20).Select(_ => new NamedPipeServerStream(name, PipeDirection.InOut, 20))];
        try
        {
            AssertGlobalExcludesArePassedOver("//./pipe/" + name);
            AssertGlobalExcludesArePassedOver("//./NUL");
        }
        finally
        {
            Array.ForEach(pipes, pipe => pipe.Dispose());
        }
    }

    [TestMethod]
    public void Run_GlobalExcludesThatCannotBeRead_IsPassedOver()
    {
        using (FileStream held = new(fixture.Write("ex", "main.rs\n"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            AssertGlobalExcludesArePassedOver("ex");
        }

        Assert.AreEqual(RipgrepFixture.Native("src/sub/deep.txt\n"), fixture.Run("--files src").Output, "it applies once it can be read");
    }

    // rg 16.0.0 lists every file, and its --debug does not name the excludes file. A path with a blank would not be recognised
    // as the setting's value, so the path is relative to the working directory.
    private void AssertGlobalExcludesArePassedOver(string path)
    {
        fixture.Variables["GIT_CONFIG_GLOBAL"] = fixture.Write("config", $"[core]\n\texcludesFile = {path}\n");

        RunResult plain = fixture.Run("--files src --sort path");
        RunResult logged = fixture.Run("--files src --sort path --debug");

        Assert.AreEqual(new RunResult(0, RipgrepFixture.Native("src/main.rs\nsrc/sub/deep.txt\n"), string.Empty), plain, path);
        Assert.AreEqual(plain.Output, logged.Output, path);
        Assert.IsFalse(logged.Error.Contains("opened gitignore file: " + Path.Combine(fixture.Root, path), StringComparison.Ordinal), logged.Error);
        Assert.IsFalse(logged.Error.Contains("dir.rs:877", StringComparison.Ordinal), logged.Error);
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_MkFifo")]
    private static extern int MakeNamedPipe([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int mode);

    [TestMethod]
    [Timeout(120_000, CooperativeCancellation = true)]
    [DataRow("--files --sort path src")]
    [DataRow("--files --sort path src docs")]
    [DataRow("--files --sort path --debug src docs")]
    public async Task Run_IgnoreFileThatIsAPipeWrittenOnce_AppliesToEveryRoot(string arguments)
    {
        using IDisposable pipe = WriteOnce("main.rs\nreadme.md\n"u8.ToArray(), out string path);

        // A second opening of a Unix pipe would wait for ever, so the run is not left to the test's own thread.
        RunResult result = await Task.Run(() => fixture.Run([.. arguments.Split(' '), "--ignore-file", path])).WaitAsync(TimeSpan.FromSeconds(60));

        Assert.AreEqual(0, result.ExitCode, result.Error);
        Assert.AreEqual(RipgrepFixture.Native("src/sub/deep.txt\n"), result.Output, result.Error);
        int opened = result.Error.Split("opened gitignore file: " + path).Length - 1;
        Assert.AreEqual(arguments.Contains("--debug", StringComparison.Ordinal) ? 1 : 0, opened, result.Error);
    }

    [TestMethod]
    public void ReadNamedFile_ThatFailed_FailsAgainWithoutBeingReadAgain()
    {
        ReadOnceOnly files = new();
        NamedFilesReadOnce once = new(files);

        IOException first = Assert.ThrowsExactly<IOException>(() => once.ReadNamedFile("endless"));
        IOException second = Assert.ThrowsExactly<IOException>(() => once.ReadNamedFile("endless"));

        Assert.AreSame(first, second);
        Assert.AreEqual(1, files.Readings);
    }

    // A named pipe whose writer writes the bytes once and goes. On Windows looking whether a pipe is there connects to it, so
    // there are two instances: one for the look and one for the reading.
    private IDisposable WriteOnce(byte[] content, out string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            string fifo = Path.Join(fixture.Root, "pipe");
            Assert.AreEqual(0, MakeNamedPipe(fifo, OwnerMayReadAndWrite));
            path = fifo;
            _ = Task.Run(() => File.WriteAllBytes(fifo, content));
            return new MemoryStream();
        }

        string name = "snip-rg-" + Guid.NewGuid().ToString("N");
        path = "//./pipe/" + name;
        NamedPipeServerStream[] servers = [.. Enumerable.Range(0, 2).Select(_ => new NamedPipeServerStream(name, PipeDirection.Out, 2))];
        foreach (NamedPipeServerStream server in servers)
        {
            _ = WriteAndCloseAsync(server, content);
        }

        return new Servers(servers);
    }

    private static async Task WriteAndCloseAsync(NamedPipeServerStream server, byte[] content)
    {
        await server.WaitForConnectionAsync();
        await server.WriteAsync(content);
        await server.DisposeAsync();
    }

    private sealed class Servers(NamedPipeServerStream[] servers) : IDisposable
    {
        public void Dispose() => Array.ForEach(servers, server => server.Dispose());
    }

    private sealed class ReadOnceOnly : IIgnoreFileSystem
    {
        public int Readings { get; private set; }

        public bool Exists(string path) => true;

        public byte[]? ReadFile(string path) => null;

        public byte[]? ReadNamedFile(string path)
        {
            Readings++;
            throw new IOException("no end");
        }
    }

    [TestMethod]
    public void Run_RootWithTrailingSeparator_KeepsIt() =>
        Assert.AreEqual("src/" + RipgrepFixture.Native("sub/deep.txt\n"), fixture.Run("--files -g *.txt src/").Output);

    [TestMethod]
    public void Run_BadLineInAWalkedFile_IsReportedAndLeavesTheExitCode()
    {
        fixture.Write("tree/.ignore", "{x\n");
        fixture.Write("tree/a", "hello\n");
        string error = $"rg: {RipgrepFixture.Native("tree/.ignore")}: line 1: {UnclosedX}\n";

        RunResult named = fixture.Run("-l hello tree");
        RunResult found = fixture.Run("-l hello -g a");

        Assert.AreEqual(new RunResult(0, RipgrepFixture.Native("tree/a\n"), error), named);
        Assert.AreEqual(0, found.ExitCode);
        Assert.AreEqual("rg: ./" + error[4..], found.Error);
        Assert.AreEqual(string.Empty, fixture.Run("--no-ignore-messages -l hello tree").Error);
        Assert.AreEqual(string.Empty, fixture.Run("--no-messages -l hello tree").Error);
    }

    [TestMethod]
    public void Run_BadLineAtTheDepthLimit_IsReportedByThreadsOnly()
    {
        fixture.Write("tree/.ignore", "{x\n");

        Assert.AreEqual(string.Empty, fixture.Run("--files -d1 -j1").Error);
        Assert.AreNotEqual(string.Empty, fixture.Run("--files -d1 -j2").Error);
    }

    [TestMethod]
    public void Run_BadLineInExclude_KeepsGitsSlash()
    {
        fixture.Write("repo/.git/info/exclude", "{x\n");

        Assert.AreEqual($"rg: {RipgrepFixture.Native("repo/.git/")}info/exclude: line 1: {UnclosedX}\n", fixture.Run("--files repo").Error);
    }

    [TestMethod]
    public void Run_BadLineAboveTheRoots_IsReportedOnceAndExits2()
    {
        fixture.Write("tree/.ignore", "{x\n");
        fixture.Write("tree/one/a", "hello\n");
        fixture.Write("tree/two/a", "hello\n");
        string shown = (OperatingSystem.IsWindows() ? @"\\?\" : string.Empty) + Path.Join(fixture.RealRoot, "tree", ".ignore");

        RunResult result = fixture.Run("-l hello tree/one tree/two --no-ignore-messages");

        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual($"rg: {shown}: line 1: {UnclosedX}\n", result.Error);
        Assert.AreEqual(3, result.SortedOutput.Split('\n').Length + 1);
    }

    [TestMethod]
    public void Run_ExplicitFiles_AreReportedEachByItself()
    {
        fixture.Write("one", "{x\n{x\n");
        fixture.Write("two", [.. "a\n"u8, 0xFF, (byte)'\n']);

        RunResult result = fixture.Run("--files --ignore-file nosuch --ignore-file one --ignore-file one --ignore-file two src docs --sort path");

        string one = $"rg: one: line 1: {UnclosedX}\none: line 2: {UnclosedX}\n";
        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual($"rg: nosuch: {RipgrepFixture.NotFound}\n{one}{one}rg: two: line 2: stream did not contain valid UTF-8\n", result.Error);
        Assert.AreEqual(string.Empty, fixture.Run("--files --ignore-file nosuch --no-ignore-files src").Error);
    }
}
